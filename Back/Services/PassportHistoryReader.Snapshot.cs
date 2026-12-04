using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Text.Json;
using Model = Common.Interfaces.Models.IModel;
using ISequence = Common.Interfaces.Models.ISequence;

namespace Back.Services;

internal sealed partial class PassportHistoryReader
{
    private sealed record SnapshotRow(long Sequence, string Payload);

    public async Task<PassportSnapshotPage?> SnapshotAsync(Guid system, DateTime at, string? objectType, long? after, CancellationToken ct)
    {
        var sections = Sections().ToArray();
        var options = sections.Select(s => s.Option).ToArray();
        if (!await Db.Set<ItSystem>().TemporalAsOf(at).AnyAsync(s => s.Id == system, ct))
            return new(false, options, [], [], null);
        if (sections.Length == 0) return new(true, [], [], [], null);
        var index = objectType is null ? 0 : Array.FindIndex(sections, s => s.Option.Code == objectType);
        if (index < 0) return null;

        var (_, model, _, fields, includeId) = sections[index];
        fields = [.. fields.OrderBy(f => f.GetColumnOrder())];
        if (includeId) fields = [.. fields, model.FindProperty(nameof(Model.Id))!];
        var titles = fields.Select(f => f.IsPrimaryKey() ? "Идентификатор" : Title(f.PropertyInfo!)).ToArray();
        var joins = new List<string>();
        var select = new List<string>();
        foreach (var field in fields)
        {
            var value = $"r.{Column(model, field.Name)}";
            var key = field.GetContainingForeignKeys().FirstOrDefault();
            if (key is not null && SnapshotLabel(key.PrincipalEntityType) is { } label)
            {
                var target = key.PrincipalEntityType;
                var alias = $"ref{joins.Count}";
                var scope = Parents.ContainsKey(target.ClrType) ? " AND " + Scope(target, alias, "@at", false) : "";
                joins.Add($"LEFT JOIN {Table(target)} FOR SYSTEM_TIME AS OF @at AS {alias} ON {alias}.{Column(target, key.PrincipalKey.Properties.Single().Name)} = {value}{scope}");
                value = $"COALESCE(NULLIF(CONVERT(nvarchar(max), {alias}.{Column(target, label.Name)}), N''), CONVERT(nvarchar(36), {value}))";
            }
            select.Add($"{value} AS {_sql.DelimitIdentifier(field.Name)}");
        }
        var seq = Column(model, nameof(ISequence.SequenceId));
        var sql = $"""
            SELECT TOP ({PageSize + 1}) r.{seq} AS Sequence,
                (SELECT {string.Join(", ", select)} FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER) AS Payload
            FROM {Table(model)} FOR SYSTEM_TIME AS OF @at AS r
            {string.Join(Environment.NewLine, joins)}
            WHERE {Scope(model, "r", "@at", false)} AND r.{seq} > @after
            ORDER BY r.{seq}
            """;
        var rows = await Db.Database.SqlQueryRaw<SnapshotRow>(sql, Instant("@at", at), new SqlParameter("@system", system),
            new SqlParameter("@after", after ?? long.MinValue)).ToListAsync(ct);
        var values = rows.Take(PageSize).Select(row =>
        {
            using var json = JsonDocument.Parse(row.Payload);
            return fields.Select(f => Format(json.RootElement.GetProperty(f.Name), f.ClrType)).ToArray();
        }).ToArray();
        return new(true, options, titles, values, rows.Count > PageSize ? rows[PageSize - 1].Sequence : null);
    }

    private IProperty? SnapshotLabel(IEntityType target)
    {
        if (!target.IsTemporal() || target[DataContextConfig.CatalogOwnerTeam] is not null ||
            !UserRoleAccess.Allows(target.ClrType, Roles, EnumLevelAccess.History)) return null;
        return new[] { "Name", "Address", "Number", "Ip", "Login" }.Select(target.FindProperty)
            .FirstOrDefault(p => p?.PropertyInfo is { } info && Readable(info));
    }
}
