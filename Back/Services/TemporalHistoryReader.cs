using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;
using System.Reflection;
using Model = Common.Interfaces.Models.IModel;
using ISequence = Common.Interfaces.Models.ISequence;

namespace Back.Services;

internal abstract class TemporalHistoryReader(DataContext context, List<Role> accessRoles)
{
    protected DataContext Db { get; } = context;
    protected List<Role> Roles { get; } = accessRoles;
    protected const int PageSize = 25;
    protected sealed record Version(DateTime At, long Seq, int Kind, Guid? Actor, Guid? ActorService, string? Label, string BeforeJson, string AfterJson);
    protected readonly ISqlGenerationHelper _sql = context.GetService<ISqlGenerationHelper>();

    protected static SqlParameter Instant(string parameter, DateTime value) => new(parameter, SqlDbType.DateTime2) { Scale = 7, Value = value };

    protected bool Readable(MemberInfo member) => UserRoleAccess.Allows(member, Roles, EnumLevelAccess.Read) &&
        UserRoleAccess.Allows(member, Roles, EnumLevelAccess.History);
    protected string Table(IEntityType model) => _sql.DelimitIdentifier(model.GetTableName()!, model.GetSchema());
    protected string Column(IEntityType model, string name) => _sql.DelimitIdentifier(model.FindProperty(name)!
        .GetColumnName(StoreObjectIdentifier.Table(model.GetTableName()!, model.GetSchema()))!);

    protected virtual string Scope(IEntityType model, string row, string at, bool before) => "1=1";

    protected string Versions(IEntityType model, IProperty[] fields, bool includeId, PassportHistoryCursor? cursor, int source,
        bool hasFrom, bool hasBefore, string filter = "1=1", bool includeService = false)
    {
        var table = Table(model);
        var id = Column(model, nameof(Model.Id));
        var start = Column(model, nameof(IAuditable.PeriodStart));
        var end = Column(model, nameof(IAuditable.PeriodEnd));
        var seq = Column(model, nameof(ISequence.SequenceId));
        var user = Column(model, nameof(IAuditable.UserBy));
        var archive = _sql.DelimitIdentifier(model.GetHistoryTableName()!, model.GetHistoryTableSchema());
        var service = Column(model, nameof(IAuditable.ServiceBy));
        var columns = string.Join(", ", fields.Select(f => Column(model, f.Name)).Concat([id, start, end, seq, user, service]).Distinct().Select(c => $"r.{c}"));
        string Actor(string column, string property, bool requested = true) => requested && Readable(model.FindProperty(property)!.PropertyInfo!) ? $"""
            CASE WHEN a.{id} IS NOT NULL THEN a.{column} ELSE COALESCE(
                (SELECT n.{column} FROM {table} FOR SYSTEM_TIME ALL AS n WHERE n.{id}=b.{id} AND n.{start}=b.{end}),
                (SELECT CASE WHEN COUNT(DISTINCT d.{column})=1 AND COUNT(d.{column})=COUNT(*) THEN MIN(d.{column}) END FROM {archive} d
                 WHERE d.{id}=b.{id} AND d.{start}=b.{end} AND d.{end}=b.{end})) END
            """ : "CAST(NULL AS uniqueidentifier)";
        var label = new[] { "Name", "Address", "Ip", "Number" }.FirstOrDefault(n => fields.Any(f => f.Name == n));
        var fallbackLabel = includeId ? $"CONVERT(nvarchar(36), COALESCE(a.{id}, b.{id}))" : "CAST(NULL AS nvarchar(36))";
        var display = label is null ? fallbackLabel :
            $"COALESCE(CONVERT(nvarchar(max), COALESCE(a.{Column(model, label)}, b.{Column(model, label)})), {fallbackLabel})";
        string Json(string row) => fields.Length == 0 ? "N'null'" : "(SELECT " + string.Join(", ", fields.Select(f =>
            $"{row}.{Column(model, f.Name)} AS {_sql.DelimitIdentifier(f.Name)}")) + " FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER)";
        // Двоичное сравнение строк сохраняет смену регистра и завершающих пробелов при любой collation.
        string Comparable(string row) => string.Join(", ", fields.Select(f => f.ClrType == typeof(string)
            ? $"CONVERT(varbinary(max), {row}.{Column(model, f.Name)})" : $"{row}.{Column(model, f.Name)}"));
        var changed = fields.Length == 0 ? "" : $" OR EXISTS(SELECT {Comparable("a")} EXCEPT SELECT {Comparable("b")})";
        var position = cursor is null || source > cursor.Source ? "1=1" :
            source < cursor.Source ? "v.At < @until" : "(v.At < @until OR v.Seq < @sequence)";
        string Range(string column) => $"r.{column} <= @until" + (hasFrom ? $" AND r.{column} >= @from" : "") +
            (hasBefore ? $" AND r.{column} < @before" : "");
        return $"""
            SELECT TOP ({PageSize + 1}) v.At, v.Seq, v.Kind, {Actor(user, nameof(IAuditable.UserBy))} AS Actor,
                {Actor(service, nameof(IAuditable.ServiceBy), includeService)} AS ActorService, {display} AS Label,
                {Json("b")} AS BeforeJson, {Json("a")} AS AfterJson
            FROM (SELECT {columns} FROM {table} FOR SYSTEM_TIME ALL AS r
                  WHERE {Range(start)} AND {Scope(model, "r", $"r.{start}", false)}) a
            FULL JOIN (SELECT {columns} FROM {table} FOR SYSTEM_TIME ALL AS r
                  WHERE r.{end} < '9999-12-31T23:59:59.9999999' AND {Range(end)}
                  AND {Scope(model, "r", $"r.{end}", true)}) b
                ON a.{id}=b.{id} AND a.{start}=b.{end}
            CROSS APPLY (VALUES (COALESCE(a.{start}, b.{end}), COALESCE(a.{seq}, b.{seq}),
                CASE WHEN a.{id} IS NULL THEN {(int)EnumHistoryType.Delete} WHEN b.{id} IS NULL THEN {(int)EnumHistoryType.Add}
                     ELSE {(int)EnumHistoryType.Update} END)) v(At, Seq, Kind)
            WHERE ({filter}) AND {position} AND (a.{id} IS NULL OR b.{id} IS NULL{changed})
            ORDER BY v.At DESC, v.Seq DESC
            """;
    }
}
