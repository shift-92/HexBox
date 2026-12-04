using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using System.ComponentModel.DataAnnotations;
using System.Data.SqlTypes;
using System.Reflection;
using System.Text.Json;
using Model = Common.Interfaces.Models.IModel;
using ISequence = Common.Interfaces.Models.ISequence;

namespace Back.Services;

internal sealed partial class PassportHistoryReader(DataContext db, List<Role> roles) : TemporalHistoryReader(db, roles)
{
    // Пути от строки к паспорту. Несколько путей означают принадлежность через любой из них.
    private static readonly Dictionary<Type, string[]> Parents = new()
    {
        [typeof(ItSystem)] = [],
        [typeof(ItSystemTeam)] = [nameof(ItSystemTeam.ItSystemId)],
        [typeof(ItSystemOwner)] = [nameof(ItSystemOwner.ItSystemId)],
        [typeof(ItSystemExploitationPerson)] = [nameof(ItSystemExploitationPerson.ItSystemId)],
        [typeof(ItSystemAdministrator)] = [nameof(ItSystemAdministrator.ItSystemId)],
        [typeof(ItSystemArchitect)] = [nameof(ItSystemArchitect.ItSystemId)],
        [typeof(ItSystemDependency)] = [nameof(ItSystemDependency.ParentId), nameof(ItSystemDependency.ChildId)],
        [typeof(Vm)] = [nameof(Vm.ItSystemId)],
        [typeof(Cluster)] = [nameof(Cluster.ItSystemId)],
        [typeof(VmDisk)] = [nameof(VmDisk.VmId)],
        [typeof(VmSoftware)] = [nameof(VmSoftware.VmId)],
        [typeof(VmAdmin)] = [nameof(VmAdmin.VmId)],
        [typeof(VmAlias)] = [nameof(VmAlias.VmId), nameof(VmAlias.ClusterId)],
        [typeof(VmDnsName)] = [nameof(VmDnsName.ClusterId)],
        [typeof(Ip)] = [nameof(Ip.VmId), nameof(Ip.ClusterId)],
        [typeof(RuleServerNet)] = [nameof(RuleServerNet.SourceId), nameof(RuleServerNet.TargetId)],
        [typeof(RuleExternalNet)] = [nameof(RuleExternalNet.IpId)],
        [typeof(RuleExternalIp)] = [nameof(RuleExternalIp.RuleId)],
        [typeof(RuleUserNet)] = [nameof(RuleUserNet.ItSystemId)],
        [typeof(RuleUserNetAccess)] = [nameof(RuleUserNetAccess.UserNetId)]
    };

    private sealed record Entry(PassportHistoryCursor Cursor, PassportHistoryItem Item);
    private IProperty[] VisibleFields(IEntityType model) => model.GetProperties().Where(p => p.Name is not (nameof(Model.Id) or
        nameof(ISequence.SequenceId) or nameof(IAuditable.PeriodStart) or nameof(IAuditable.PeriodEnd) or nameof(IAuditable.UserBy) or
        nameof(IAuditable.ServiceBy)) && p.PropertyInfo is { } info && !info.IsDefined(typeof(HistoryIgnoreAttribute)) && Readable(info)).ToArray();

    private IEnumerable<(int Source, IEntityType Model, PassportHistoryType Option, IProperty[] Fields, bool IncludeId)> Sections()
    {
        var source = 0;
        var metadata = Db.GetService<IDesignTimeModel>().Model;
        foreach (var type in Parents.Keys)
        {
            source++;
            if (!UserRoleAccess.Allows(type, Roles, EnumLevelAccess.History)) continue;
            var model = metadata.FindEntityType(type)!;
            var fields = VisibleFields(model);
            var includeId = Readable(model.FindProperty(nameof(Model.Id))!.PropertyInfo!);
            if (fields.Length > 0 || includeId)
                yield return (source, model, new(Data.DataNameTypes[type], Title(type)), fields, includeId);
        }
    }

    public async Task<PassportHistoryPage> ReadAsync(Guid system, PassportHistoryCursor? cursor, CancellationToken ct,
        string? objectType = null, DateTime? from = null, DateTime? before = null, bool typesOnly = false)
    {
        var sections = Sections().ToArray();
        PassportHistoryType[] types = [.. sections.Select(s => s.Option), new(Ticket.OBJECT_TYPE, "Применение заявки")];
        if (typesOnly) return new([], null) { Types = types };
        var entries = new List<Entry>();
        var until = new DateTime(cursor?.Ticks ?? DateTime.MaxValue.Ticks, DateTimeKind.Utc);
        foreach (var (source, model, option, fields, includeId) in sections)
        {
            if (objectType != null && objectType != option.Code) continue;
            var query = Versions(model, fields, includeId, cursor, source, from.HasValue, before.HasValue);
            List<object> args = [new SqlParameter("@system", system), Instant("@until", until), new SqlParameter("@sequence", cursor?.Sequence ?? 0L)];
            if (from.HasValue) args.Add(Instant("@from", from.Value));
            if (before.HasValue) args.Add(Instant("@before", before.Value));
            var versions = await Db.Database.SqlQueryRaw<Version>(query, [.. args]).ToListAsync(ct);
            foreach (var version in versions)
            {
                var action = (EnumHistoryType)version.Kind;
                var item = new PassportHistoryItem(DateTime.SpecifyKind(version.At, DateTimeKind.Utc), version.Actor, option.Title,
                    version.Label, action, Changes(version, fields, action));
                entries.Add(new(new(version.At.Ticks, source, version.Seq), item));
            }
        }

        if (objectType is null or Ticket.OBJECT_TYPE) await AddCompletedTickets(entries, system, cursor, until, from, before, ct);
        var sorted = entries.OrderByDescending(e => e.Cursor.Ticks).ThenBy(e => e.Cursor.Source)
            .ThenByDescending(e => e.Cursor.Sequence).Take(PageSize + 1).ToArray();
        return new([.. sorted.Take(PageSize).Select(e => e.Item)], sorted.Length > PageSize ? sorted[PageSize - 1].Cursor : null)
        { Types = types };
    }

    private async Task AddCompletedTickets(List<Entry> entries, Guid system, PassportHistoryCursor? cursor, DateTime until,
        DateTime? from, DateTime? before, CancellationToken ct)
    {
        // Завершение имеет явную ссылку на заявку. Время статуса и граница SQL-версии имеют разный смысл.
        const int ticketSource = 0;
        if (until < SqlDateTime.MinValue.Value || before <= SqlDateTime.MinValue.Value || from > SqlDateTime.MaxValue.Value) return;
        var tickets = Db.Set<TicketStatus>().Where(s => s.Status == EnumTicketStatus.Completed &&
            s.Ticket.Status == EnumTicketStatus.Completed && s.Ticket.MainObjectType == ItSystem.OBJECT_TYPE && s.Ticket.MainObjectKey == system);
        if (from > SqlDateTime.MinValue.Value)
        {
            var lower = new SqlDateTime(from.Value).Value;
            tickets = lower < from ? tickets.Where(s => s.DateTimeUtc > lower) : tickets.Where(s => s.DateTimeUtc >= lower);
        }
        if (before <= SqlDateTime.MaxValue.Value)
        {
            var upper = new SqlDateTime(before.Value).Value;
            tickets = upper < before ? tickets.Where(s => s.DateTimeUtc <= upper) : tickets.Where(s => s.DateTimeUtc < upper);
        }
        if (cursor != null && until <= SqlDateTime.MaxValue.Value)
        {
            // Статус хранится в datetime, версии в datetime2(7). Сохраняем порядок даже между двумя тиками datetime.
            var boundary = new SqlDateTime(until).Value;
            tickets = tickets.Where(s => s.DateTimeUtc < boundary || s.DateTimeUtc == boundary &&
                (boundary < until || boundary == until && ticketSource == cursor.Source && s.SequenceId < cursor.Sequence));
        }
        var outer = UserRoleAccess.Allows(typeof(Ticket), Roles, EnumLevelAccess.Read) &&
            UserRoleAccess.Allows(typeof(Ticket).GetProperty(nameof(Ticket.OuterKey))!, Roles, EnumLevelAccess.Read);
        var showUser = UserRoleAccess.Allows(typeof(TicketStatus).GetProperty(nameof(TicketStatus.UserId))!, Roles, EnumLevelAccess.Read);
        var statuses = await tickets.OrderByDescending(s => s.DateTimeUtc).ThenByDescending(s => s.SequenceId).Take(PageSize + 1)
            .Select(s => new { s.DateTimeUtc, s.SequenceId, UserId = showUser ? s.UserId : null, s.TicketId, Label = outer ? s.Ticket.OuterKey : null }).ToListAsync(ct);
        foreach (var s in statuses)
            entries.Add(new(new(s.DateTimeUtc.Ticks, ticketSource, s.SequenceId), new(DateTime.SpecifyKind(s.DateTimeUtc, DateTimeKind.Utc),
                s.UserId, "Заявка применена", s.Label, null, [], s.TicketId)));
    }

    private static string Title(MemberInfo member) => member.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? member.Name;
    protected override string Scope(IEntityType model, string row, string at, bool before)
    {
        if (model.ClrType == typeof(ItSystem)) return $"{row}.{Column(model, nameof(Model.Id))} = @system";
        var routes = new List<string>();
        foreach (var field in Parents[model.ClrType])
        {
            var fk = model.FindProperty(field)!;
            var parent = fk.GetContainingForeignKeys().Single().PrincipalEntityType;
            var key = $"{row}.{Column(model, field)}";
            if (parent.ClrType == typeof(ItSystem)) { routes.Add($"{key} = @system"); continue; }
            var p = row + "p";
            var start = Column(parent, nameof(IAuditable.PeriodStart));
            var end = Column(parent, nameof(IAuditable.PeriodEnd));
            routes.Add($"""
                EXISTS (SELECT 1 FROM {Table(parent)} FOR SYSTEM_TIME ALL AS {p}
                    WHERE {p}.{Column(parent, nameof(Model.Id))} = {key}
                    AND {p}.{start} {(before ? "<" : "<=")} {at} AND {p}.{end} {(before ? ">=" : ">")} {at}
                    AND {Scope(parent, p, at, before)})
                """);
        }
        var scope = "(" + string.Join(" OR ", routes) + ")";
        return model.ClrType == typeof(Ip) ? $"{row}.{Column(model, nameof(Ip.TicketId))} IS NULL AND {scope}" : scope;
    }

    private static PassportFieldChange[] Changes(Version version, IProperty[] fields, EnumHistoryType action)
    {
        if (fields.Length == 0) return [];
        using var before = JsonDocument.Parse(version.BeforeJson);
        using var after = JsonDocument.Parse(version.AfterJson);
        var result = new List<PassportFieldChange>();
        foreach (var field in fields)
        {
            var old = before.RootElement.GetProperty(field.Name);
            var value = after.RootElement.GetProperty(field.Name);
            if (action == EnumHistoryType.Update && JsonElement.DeepEquals(old, value)) continue;
            result.Add(new(Title(field.PropertyInfo!), Format(old, field.ClrType), Format(value, field.ClrType)));
        }
        return [.. result];
    }

    private static string? Format(JsonElement value, Type type)
    {
        if (value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind == JsonValueKind.True) return "Да";
        if (value.ValueKind == JsonValueKind.False) return "Нет";
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type.IsEnum && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)) return Enum.ToObject(type, number).ToString();
        return value.ToString();
    }
}
