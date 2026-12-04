using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using System.Linq.Dynamic.Core;
using System.Linq.Dynamic.Core.Exceptions;
using System.Reflection;
using System.Text.Json;

namespace Back.Controllers;

public partial class CmdbControllerBase<T>
{
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet("DeletedObjects")]
    public async Task<ActionResult<Result<T>>> DeletedObjects([ModelBinder(typeof(ParametersModelBuilder))] QueryParameters query,
        [FromQuery] string[] fields, CancellationToken ct)
    {
        var page = query.Page.GetValueOrDefault();
        var size = query.Size.GetValueOrDefault(100);
        if (page < 0 || size < 1 || size > (query.GroupValues ? 5000 : 100) || (long)page * size > int.MaxValue)
            return BadRequest("Недопустимый номер или размер страницы.");
        if (HttpContext.Items[ClaimsTransformer.TrustedServiceUserKey] is not Guid userId || userId == Guid.Empty)
            return Forbid();

        await using var db = await dataContextFactory.CreateDbContextAsync(ct);
        var model = db.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(T));
        if (model?.IsTemporal() != true) return BadRequest("Каталог не поддерживает историю.");
        var roles = await UserRoleAccess.Roles(db, userId).Include(role => role.Accesses).AsNoTracking().ToListAsync(ct);
        bool CanReadHistory(MemberInfo member) => UserRoleAccess.Allows(member, roles, EnumLevelAccess.Read) &&
            UserRoleAccess.Allows(member, roles, EnumLevelAccess.History);
        if (!UserRoleAccess.Allows(typeof(T), roles, EnumLevelAccess.History)) return Forbid();

        const string idField = nameof(Common.Interfaces.Models.IModel.Id);
        var selection = fields.Append(idField).Append(nameof(IAuditable.PeriodEnd)).Distinct().ToArray();
        if (selection.Any(name => model.FindProperty(name)?.PropertyInfo is not { } property || !CanReadHistory(property)))
            return Forbid();

        var rows = LatestDeletedRows(db, model).Where(row => row.Id != DefaultGuid.ND);
        if (model[DataContextConfig.CatalogReservation] is string reservation)
            rows = rows.Where(row => EF.Property<Guid?>(row, reservation) == null);
        if (model[DataContextConfig.CatalogOwnerTeam] is string && !roles.Any(role => role.Id == EnumRole.Administrator.ToGuid()))
        {
            var teams = db.Set<TeamUser>().Where(member => member.UserId == userId).Select(member => (Guid?)member.TeamId);
            if (typeof(IHardwareProfile).IsAssignableFrom(typeof(T)))
            {
                var hardware = db.Set<HardwareMain>().TemporalAll();
                rows = rows.Where(row => hardware.Any(h => h.Id == row.Id &&
                    h.PeriodStart < EF.Property<DateTime>(row, nameof(IAuditable.PeriodEnd)) &&
                    h.PeriodEnd >= EF.Property<DateTime>(row, nameof(IAuditable.PeriodEnd)) && teams.Contains(h.TeamId)));
            }
            else
                rows = VisibleCatalogRows(rows, model, teams).Cast<T>();
        }

        var type = new T().GetObjectType();
        var deletions = db.Set<History>().Where(change => change.Type == type && change.Action == EnumHistoryType.Delete);
        var snapshots = rows.Select(row => new
        {
            Snapshot = row,
            // Без отметки SessionContext последнюю правку мог выполнить другой пользователь.
            DeletedBy = EF.Property<DateTime>(row, nameof(IAuditable.PeriodStart)) == EF.Property<DateTime>(row, nameof(IAuditable.PeriodEnd))
                ? EF.Property<Guid>(row, nameof(IAuditable.UserBy))
                : deletions.Where(change => change.Key == row.Id.ToString().ToUpper() &&
                        change.DateTimeUtc >= EF.Property<DateTime>(row, nameof(IAuditable.PeriodStart)))
                    .OrderByDescending(change => change.SequenceId).Select(change => change.UserId).FirstOrDefault()
        });
        var columns = selection.Select(field => field == nameof(IAuditable.UserBy) ? $"DeletedBy as {field}" : $"Snapshot.{field} as {field}");
        var projected = snapshots.Select($"new({string.Join(", ", columns)})");
        if (TicketPayloadProjection.ReadsPayload(projected.Expression)) return Forbid();
        // Условия таблицы применяются к разрешённым полям снимка, включая вычисленного автора удаления.
        try
        {
            if (!string.IsNullOrEmpty(query.Where)) projected = projected.Where(query.Where, query.WhereValues ?? []);
            if (query.SelectedValues is { } filters) projected = FilterSelectedValues(projected, filters);
            if (query.GroupValues) return await ReadFilterValues(projected.Select(query.Select), query, size, ct);
        }
        catch (ParseException ex) { return BadRequest(GetErrorParseMessage(ex, "фильтр")); }
        catch (JsonException) { return BadRequest("Значение фильтра не соответствует типу поля."); }

        var total = await projected.Select<Guid>(idField).CountAsync(ct);
        var ordered = projected.OrderBy($"{nameof(IAuditable.PeriodEnd)} desc, {idField}");
        return Ok(new { Total = total, Content = await ordered.Skip(page * size).Take(size).ToDynamicListAsync(ct) });
    }

    private static IQueryable<T> LatestDeletedRows(DataContext db, IEntityType model)
    {
        var sql = db.GetService<ISqlGenerationHelper>();
        var table = StoreObjectIdentifier.Table(model.GetTableName()!, model.GetSchema());
        string Column(string property) => sql.DelimitIdentifier(model.FindProperty(property)!.GetColumnName(table)!);
        var live = sql.DelimitIdentifier(table.Name, table.Schema);
        var archive = sql.DelimitIdentifier(model.GetHistoryTableName()!, model.GetHistoryTableSchema());
        var id = Column(nameof(Common.Interfaces.Models.IModel.Id));
        var start = Column(nameof(IAuditable.PeriodStart));
        var end = Column(nameof(IAuditable.PeriodEnd));
        // SessionContext записывает автора перед DELETE. FOR SYSTEM_TIME ALL пропускает
        // его версию, если UPDATE и DELETE выполнены в одной транзакции.
        var query = $"""
            SELECT ranked.* FROM (
                SELECT h.*, ROW_NUMBER() OVER (PARTITION BY h.{id} ORDER BY h.{end} DESC, h.{start} DESC) AS version_rank
                FROM {archive} AS h
                WHERE NOT EXISTS (SELECT 1 FROM {live} AS current_row WHERE current_row.{id} = h.{id})
            ) AS ranked WHERE ranked.version_rank = 1
            """;
        return db.Set<T>().FromSqlRaw(query).AsNoTracking();
    }
}
