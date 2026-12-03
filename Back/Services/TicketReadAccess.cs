using Common.Ticket.Engine;
using Common.Ticket.Metadata;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using TicketModel = Common.Models.Ticket.Ticket;

namespace Back.Services;

internal sealed class TicketReadAccess
{
    private readonly Dictionary<string, HashSet<string>> _fields;
    public Dictionary<string, string[]> ReadableFields { get; }
    public string Version { get; }
    public bool CanReadOuterKey { get; }

    internal static IQueryable<ItSystem> VisibleSystems(DataContext db, List<Role> roles, Guid userId)
    {
        var systems = db.Set<ItSystem>().AsQueryable();
        if (!UserRoleAccess.Allows(typeof(ItSystem), roles, EnumLevelAccess.TicketRead)) return systems.Where(system => false);
        if (CanReadAllSystems(roles)) return systems;
        return systems.Where(s => s.Owners.Any(o => o.UserId == userId) || s.ExploitationPersons.Any(p => p.UserId == userId)
            || s.Teams.Any(t => t.Team.TeamUsers.Any(u => u.UserId == userId)));
    }

    internal static bool CanReadAllSystems(List<Role> roles) => roles.Any(r => r.Id == EnumRole.Administrator.ToGuid() ||
        r.Id == EnumRole.Architect.ToGuid() || r.Id == EnumRole.InformationSecurity.ToGuid() ||
        r.Id == EnumRole.NetworkInfrastructure.ToGuid() || r.Id == EnumRole.ServerInfrastructure.ToGuid());

    public TicketReadAccess(ModelRegistry registry, List<Role> roles)
    {
        var admin = roles.Any(r => r.Id == EnumRole.Administrator.ToGuid());
        var grants = roles.SelectMany(r => r.Accesses).Where(a => a.Level.HasFlag(EnumLevelAccess.TicketRead)).ToArray();
        bool Readable(MemberInfo member) => member.GetCustomAttribute<AccessAttribute>() is { } a
            && a.Levels.HasFlag(EnumLevelAccess.TicketRead)
            && (admin || grants.Any(g => a.Access.StartsWith(g.Access, StringComparison.OrdinalIgnoreCase)));

        var models = registry.All.Where(m => Readable(m.ClrType)).OrderBy(m => m.Name, StringComparer.Ordinal).ToArray();
        var types = models.Select(m => m.Name).ToHashSet();
        ReadableFields = models.ToDictionary(m => m.Name, m => m.Properties.Values.Where(p => Readable(p)
            && !m.References.Any(r => r.Property == p.Name && !types.Contains(r.TargetType)))
            .Select(p => p.Name).Order(StringComparer.Ordinal).ToArray());
        _fields = ReadableFields.ToDictionary(x => x.Key, x => x.Value.ToHashSet());
        CanReadOuterKey = UserRoleAccess.Allows(typeof(TicketModel), roles, EnumLevelAccess.Read) &&
            UserRoleAccess.Allows(typeof(TicketModel).GetProperty(nameof(TicketModel.OuterKey))!, roles, EnumLevelAccess.Read);
        Version = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { ReadableFields, CanReadOuterKey })));
    }

    public bool CanRead(string type, string? field = null) =>
        _fields.TryGetValue(type, out var fields) && (field == null || fields.Contains(field));

    public List<TicketEntityState> Rows(EditorState state) =>
        [.. state.Entities.Values.Where(row => CanRead(row.Key.Type)).Select(Row)];

    private TicketEntityState Row(TicketEntityState row) => new()
    {
        Key = row.Key,
        IsDeleted = row.IsDeleted,
        Properties = row.Properties.Where(p => CanRead(row.Key.Type, p.Key)).ToDictionary(p => p.Key, p => VisibleValue(row.Key.Type, p.Key, p.Value))
    };

    private JsonElement VisibleValue(string type, string field, JsonElement value) =>
        DeferredRuleIp.Supports(type, field) && DeferredRuleIp.Host(value) is { } host && !CanRead(host.Type)
            ? ChangeJson.Value(DefaultGuid.ND) : value;

    private List<PatchOperation> Operations(List<PatchOperation> source)
    {
        List<PatchOperation> result = [];
        foreach (var op in source)
        {
            var path = Patch.Parse(op.Path);
            if (!CanRead(path.Key.Type, path.Property)) continue;
            result.Add(path.Part == "entity" ? Patch.Add(Row(op.Value.Deserialize<TicketEntityState>(ChangeJson.Options)!)) :
                path.Property is { } field ? op with { Value = VisibleValue(path.Key.Type, field, op.Value) } : op);
        }
        return result;
    }

    public StoredAction Action(StoredAction action)
    {
        var ops = Operations(action.Operations);
        var groups = action.DeletionGroups?.Select(g => new DeletionGroup(g.GroupId,
            [.. g.Roots.Where(k => CanRead(k.Type))], [.. g.Entities.Where(k => CanRead(k.Type))]))
            .Where(g => g.Entities.Count > 0).ToList();
        return action with
        {
            Operations = ops,
            InverseOperations = Operations(action.InverseOperations),
            DeletionGroups = groups,
            Title = ops.Count == 0 ? string.Empty : $"Изменение {string.Join(", ", ops.Select(op => Patch.Parse(op.Path).Key.Type).Distinct())}",
            UserId = ops.Count == 0 ? Guid.Empty : action.UserId
        };
    }
}
