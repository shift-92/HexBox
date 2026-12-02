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
    public async Task<IActionResult> GetCatalogDeleteDependencies(Guid id, CancellationToken ct)
    {
        var userId = HttpContext.GetUserId();
        if (userId == Guid.Empty || !User.HasClaim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_SERVICE)) return Forbid();
        await using var db = await dataContextFactory.CreateDbContextAsync(ct);
        var model = db.Model.FindEntityType(typeof(T))!;
        var roles = await UserRoleAccess.Roles(db, userId).Include(role => role.Accesses).AsNoTracking().ToListAsync(ct);
        var admin = roles.Any(role => role.Id == EnumRole.Administrator.ToGuid());
        if (model[DataContextConfig.CatalogDeleteParents] is not string[] || !CanReadCatalogType(typeof(T), roles) ||
            !UserRoleAccess.Allows(typeof(T), roles, EnumLevelAccess.Remove) || typeof(T) == typeof(FieldSetting) && !admin) return Forbid();

        var teams = admin ? null : db.Set<TeamUser>().Where(member => member.UserId == userId).Select(member => (Guid?)member.TeamId);
        var root = await VisibleDependencyRows(db.Set<T>(), model, teams).Cast<T>().SingleOrDefaultAsync(row => row.Id == id, ct);
        if (root is null) return NotFound();

        var groups = new List<CatalogDependencyGroup>();
        var hidden = false;
        foreach (var dependency in Validation.DependentRows(db.Entry(root), true))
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
            var visible = VisibleDependencyRows(dependency.Rows, child, teams);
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
                var values = await visible.OrderBy(label.Name == nameof(IModel.Id) ? label.Name : $"{label.Name}, Id")
                    .Select(label.Name).Cast<object?>().ToListAsync(ct);
                labels = [.. values.Select(value => string.IsNullOrWhiteSpace(value?.ToString()) ? "Без названия" : value!.ToString()!)];
            }
            groups.Add(new(title, count, labels) { ObjectType = Data.DataNameTypes.GetValueOrDefault(child.ClrType), ForeignKey = dependency.ForeignKey });
        }
        return Ok(new CatalogDeleteDependencies([.. groups.OrderBy(group => group.Title)], hidden));
    }

    private static IQueryable VisibleDependencyRows(IQueryable rows, IEntityType model, IQueryable<Guid?>? teams)
    {
        var visible = VisibleCatalogRows(rows, model, teams).Where("Id != @0", DefaultGuid.ND);
        return model[DataContextConfig.CatalogReservation] is string reservation ? visible.Where($"{reservation} == null") : visible;
    }
}
