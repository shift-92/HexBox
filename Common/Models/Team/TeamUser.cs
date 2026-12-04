using Common.Interfaces;
using Common.Interfaces.Models;

namespace Common.Models.Team;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class TeamUser : IModel, IAuditable, ISequence, IChildUser
{
    public const string OBJECT_TYPE = TEAM_USER;

    public const string OBJECT_NAME = TEAM_USER_NAME;
    public const string TITLE = "Пользователи команды";

    public const string OBJECT_ACCESS = TEAM_USER_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Команда")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Add | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(TeamId))]
    [MainObject(nameof(Team))]
    public Guid TeamId { get; set; }

    [Display(Name = "Пользователь")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Add | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(UserId))]
    [MainObject(nameof(User))]
    public Guid UserId { get; set; }

    [Display(Name = "Группы")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(Groups))]
    public string? Groups { get; set; }

    [Display(Name = "Начало периода")]
    [Access(OBJECT_ACCESS + "99" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(PeriodStart))]
    [HistoryIgnore]
    [JsonInclude]
    public DateTime PeriodStart { get; private set; }

    [Display(Name = "Конец периода")]
    [Access(OBJECT_ACCESS + "100" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(PeriodEnd))]
    [HistoryIgnore]
    [JsonInclude]
    public DateTime PeriodEnd { get; private set; }

    [Display(Name = "Автор")]
    [Access(OBJECT_ACCESS + "101" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(UserBy))]
    public Guid UserBy { get; set; }

    [Display(Name = "Сервис")]
    [Access(OBJECT_ACCESS + "102" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(ServiceBy))]
    public Guid? ServiceBy { get; set; }

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(SequenceId))]
    public long SequenceId { get; set; }

    public virtual Team Team { get; set; } = null!;

    public virtual User.User User { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;

    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => ModelDescription.UserAssignment(Team?.Name, TeamId, User, UserId);

    public string ToDescription() => ModelDescription.UserAssignment(Team?.Name, TeamId, User, UserId, includeFullName: true, detail: Groups);
}
