using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Text.Json;

namespace Back.Services;

internal sealed class AccessHistoryReader(DataContext db, List<Role> roles) : TemporalHistoryReader(db, roles)
{
    public async Task<AccessHistoryPage?> ReadAsync(string? type, Guid? subject, DateTime? from, DateTime? before,
        PassportHistoryCursor? cursor, CancellationToken ct)
    {
        var entries = new List<(PassportHistoryCursor Cursor, AccessHistoryItem Item)>();
        var metadata = Db.GetService<IDesignTimeModel>().Model;
        var allowed = false;
        foreach (var (source, section) in AccessHistorySection.All.Index())
        {
            if (type != null && section.Type != type) continue;
            var model = metadata.FindEntityType(Data.DataTypes[section.Type].Type)!;
            var fields = section.Fields.Select(name => model.FindProperty(name)!).ToArray();
            if (!UserRoleAccess.Allows(model.ClrType, Roles, EnumLevelAccess.History) ||
                !fields.All(field => Readable(field.PropertyInfo!))) continue;
            allowed = true;
            var filters = new List<string>();
            List<object> args = [Instant("@until", new DateTime(cursor?.Ticks ?? DateTime.MaxValue.Ticks)),
                new SqlParameter("@sequence", cursor?.Sequence ?? 0L)];
            if (from.HasValue) args.Add(Instant("@from", from.Value));
            if (before.HasValue) args.Add(Instant("@before", before.Value));
            if (subject.HasValue)
            {
                var ids = fields.Where(f => (Nullable.GetUnderlyingType(f.ClrType) ?? f.ClrType) == typeof(Guid))
                    .SelectMany(f => new[] { $"a.{Column(model, f.Name)}", $"b.{Column(model, f.Name)}" });
                filters.Add($"@subject IN ({string.Join(", ", ids)})");
                args.Add(new SqlParameter("@subject", subject.Value));
            }
            if (model.ClrType == typeof(Team))
            {
                var group = Column(model, nameof(Team.GroupId));
                filters.Add($"COALESCE(a.{group}, b.{group}) IS NOT NULL");
            }
            var query = Versions(model, fields, false, cursor, source, from.HasValue, before.HasValue,
                filters.Count == 0 ? "1=1" : string.Join(" AND ", filters), includeService: true);
            foreach (var row in await Db.Database.SqlQueryRaw<Version>(query, [.. args]).ToListAsync(ct))
            {
                var action = (EnumHistoryType)row.Kind;
                entries.Add((new(row.At.Ticks, source, row.Seq), new(DateTime.SpecifyKind(row.At, DateTimeKind.Utc),
                    row.Actor, row.ActorService, section.Type, action, action == EnumHistoryType.Add ? null : Values(row.BeforeJson),
                    action == EnumHistoryType.Delete ? null : Values(row.AfterJson))));
            }
        }
        if (!allowed) return null;
        var sorted = entries.OrderByDescending(e => e.Cursor.Ticks).ThenBy(e => e.Cursor.Source)
            .ThenByDescending(e => e.Cursor.Sequence).Take(PageSize + 1).ToList();
        return new([.. sorted.Take(PageSize).Select(e => e.Item)], sorted.Count > PageSize ? sorted[PageSize - 1].Cursor : null);
    }

    private static Dictionary<string, string?> Values(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.EnumerateObject().ToDictionary(p => p.Name,
            p => p.Value.ValueKind == JsonValueKind.Null ? null : p.Value.ToString());
    }
}
