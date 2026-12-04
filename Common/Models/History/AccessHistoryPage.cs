namespace Common.Models.History;

public sealed record AccessHistorySection(string Type, string Title, params string[] Fields)
{
    // Порядок разделов входит в курсор журнала.
    public static IReadOnlyList<AccessHistorySection> All { get; } =
    [
        new(RoleAccess.OBJECT_TYPE, "Права роли", nameof(RoleAccess.RoleId), nameof(RoleAccess.Access), nameof(RoleAccess.Level)),
        new(RoleUser.OBJECT_TYPE, "Роли пользователей", nameof(RoleUser.RoleId), nameof(RoleUser.UserId)),
        new(RoleTeam.OBJECT_TYPE, "Роли команд", nameof(RoleTeam.RoleId), nameof(RoleTeam.TeamId)),
        new(RoleService.OBJECT_TYPE, "Роли сервисов", nameof(RoleService.RoleId), nameof(RoleService.ServiceId)),
        new(TeamUser.OBJECT_TYPE, "Участники команд", nameof(TeamUser.TeamId), nameof(TeamUser.UserId)),
        new(TeamOwner.OBJECT_TYPE, "Владельцы команд", nameof(TeamOwner.TeamId), nameof(TeamOwner.UserId)),
        new(TEAM, "Группы AD команд", nameof(Team.Team.Id), nameof(Team.Team.GroupId))
    ];
}

public sealed record AccessHistoryPage(AccessHistoryItem[] Items, PassportHistoryCursor? Next);
public sealed record AccessHistoryItem(DateTime DateUtc, Guid? Author, Guid? AuthorService, string Type, EnumHistoryType Action,
    Dictionary<string, string?>? Before, Dictionary<string, string?>? After);
