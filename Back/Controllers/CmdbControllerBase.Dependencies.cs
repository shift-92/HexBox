using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata;
using System.ComponentModel.DataAnnotations;
using System.Linq.Dynamic.Core;
using System.Reflection;
using IModel = Common.Interfaces.Models.IModel;

namespace Back.Controllers;

public partial class CmdbControllerBase<T>
{
    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    [HttpGet("CatalogDeleteDependencies/{id:guid}")]
    public Task<IActionResult> GetCatalogDeleteDependencies(Guid id, CancellationToken ct) =>
        PreviewCatalogDependencies([id], summary: false, ct);

    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    [HttpPost("CatalogDeleteDependencies")]
    public Task<IActionResult> GetBulkDeleteDependencies([FromBody] Guid[] ids, CancellationToken ct) =>
        PreviewCatalogDependencies(ids, summary: true, ct);

    private async Task<IActionResult> PreviewCatalogDependencies(Guid[] ids, bool summary, CancellationToken ct)
    {
        if (ids is not { Length: > 0 } || ids.Distinct().Count() != ids.Length)
            return BadRequest("Требуется непустой набор уникальных строк.");
        var userId = HttpContext.GetUserId();
        if (userId == Guid.Empty || !User.HasClaim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_SERVICE)) return Forbid();
        await using var db = await dataContextFactory.CreateDbContextAsync(ct);
        var model = db.Model.FindEntityType(typeof(T))!;
        var roles = await UserRoleAccess.Roles(db, userId).Include(role => role.Accesses).AsNoTracking().ToListAsync(ct);
        var admin = roles.Any(role => role.Id == EnumRole.Administrator.ToGuid());
        if (model[DataContextConfig.CatalogDeleteParents] is not string[] || typeof(T) == typeof(FieldSetting) && !admin) return Forbid();
        if (!CanReadCatalogType(typeof(T), roles) || !UserRoleAccess.Allows(typeof(T), roles, EnumLevelAccess.Remove))
        {
            if (typeof(T) != typeof(TeamUser) || await db.Set<TeamUser>().CountAsync(member => ids.Contains(member.Id) &&
                member.Team.Owners.Any(owner => owner.UserId == userId), ct) != ids.Length) return Forbid();
        }

        var teams = admin ? null : db.Set<TeamUser>().Where(member => member.UserId == userId).Select(member => (Guid?)member.TeamId);
        var roots = await VisibleCatalogObjects(db.Set<T>(), model, teams).Cast<T>().Where(row => ids.Contains(row.Id)).ToListAsync(ct);
        if (roots.Count != ids.Length) return NotFound("Одна из выбранных записей недоступна.");
        if (summary)
        {
            var blocked = new List<Guid>();
            foreach (var row in roots)
            {
                foreach (var dependency in Validation.DependentRows(db.Entry(row), true))
                {
                    if (!await dependency.Rows.Cast<object>().AnyAsync(ct)) continue;
                    blocked.Add(row.Id);
                    break;
                }
            }
            return Ok(blocked);
        }

        var groups = new List<CatalogDependencyGroup>();
        var hidden = false;
        foreach (var dependency in Validation.DependentRows(db.Entry(roots[0]), true))
        {
            var child = dependency.Model;
            var total = await dependency.Rows.Cast<object>().CountAsync(ct);
            if (total == 0) continue;
            bool Readable(IProperty field) => field.PropertyInfo is { } info && UserRoleAccess.Allows(info, roles, EnumLevelAccess.Read);
            if (!typeof(IModel).IsAssignableFrom(child.ClrType) || !CanReadCatalogType(child.ClrType, roles) ||
                dependency.Fields.Any(field => !Readable(field)) || child.ClrType == typeof(FieldSetting) && !admin)
            {
                hidden = true;
                continue;
            }
            var visible = VisibleCatalogObjects(dependency.Rows, child, teams);
            if (child.ClrType == typeof(Ticket))
            {
                var systems = TicketReadAccess.VisibleSystems(db, roles, userId).Select(system => system.Id);
                visible = visible.Cast<Ticket>().Where(ticket => ticket.MainObjectType == ItSystem.OBJECT_TYPE && systems.Contains(ticket.MainObjectKey));
            }
            var count = await visible.Cast<object>().CountAsync(ct);
            hidden |= count < total;
            if (count == 0) continue;
            var title = child.ClrType.GetCustomAttribute<DisplayAttribute>()?.Name ?? child.ClrType.Name;
            if (child.GetForeignKeys().Count(key => key.PrincipalEntityType == model) > 1)
                title += " — " + string.Join(", ", dependency.Fields.Select(field => field.PropertyInfo?.GetCustomAttribute<DisplayAttribute>()?.Name ?? field.Name));
            var label = new[] { nameof(IName.Name), nameof(Ip.Address), nameof(VmDisk.Number), nameof(Subnet.Mask), nameof(Ticket.OuterKey), nameof(IModel.Id) }
                .Select(child.FindProperty).OfType<IProperty>().FirstOrDefault(Readable);
            string[] labels = [];
            if (label is not null)
            {
                if (label.Name == nameof(IModel.Id))
                {
                    var idsForLabels = await visible.OrderBy(label.Name).Select<Guid>(label.Name).ToListAsync(ct);
                    labels = [.. idsForLabels.Select(id => id.ToString())];
                }
                else
                {
                    var names = await visible.OrderBy($"{label.Name}, Id").Select<string?>(label.Name).ToListAsync(ct);
                    labels = [.. names.Select(name => string.IsNullOrWhiteSpace(name) ? "Без названия" : name)];
                }
            }
            groups.Add(new(title, count, labels) { ObjectType = Data.DataNameTypes.GetValueOrDefault(child.ClrType), ForeignKey = dependency.ForeignKey });
        }
        return Ok(new CatalogDeleteDependencies([.. groups.OrderBy(group => group.Title)], hidden));
    }

    private static IQueryable VisibleCatalogObjects(IQueryable rows, IEntityType model, IQueryable<Guid?>? teams)
    {
        var visible = VisibleCatalogRows(rows, model, teams).Where("Id != @0", DefaultGuid.ND);
        return model[DataContextConfig.CatalogReservation] is string reservation ? visible.Where($"{reservation} == null") : visible;
    }
}
