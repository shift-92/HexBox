using Common.Interfaces.Models;

namespace Common.Models.Team;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class Team : IModel, INameDescription, IAuditable, ISequence
{
    public const string OBJECT_TYPE = TEAM;

    public const string OBJECT_NAME = TEAM_NAME;
    public const string TITLE = "Команды";

    private const string OBJECT_ACCESS = TEAM_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Наименование")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(30, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [NotEmpty]
    [Unique]
    [Select(nameof(Name))]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(200, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Description))]
    public string? Description { get; set; }

    [Display(Name = "Группа")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Select(nameof(GroupId))]
    [MainObject(nameof(Group))]
    public Guid? GroupId { get; set; }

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

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    [HistoryIgnore]
    public TeamGroup? Group { get; set; }

    [PredictField(nameof(TeamOwner.TeamId))]
    public virtual ICollection<TeamOwner> Owners { get; set; } = [];

    [PredictField(nameof(TeamUser.TeamId))]
    public virtual ICollection<TeamUser> TeamUsers { get; set; } = [];

    [PredictField(nameof(ItSystemTeam.TeamId))]
    public virtual ICollection<ItSystemTeam> ItSystems { get; set; } = [];

    [PredictField(nameof(Hardware.HardwareMain.TeamId))]
    public virtual ICollection<Hardware.HardwareMain> Hardwares { get; set; } = [];

    [PredictField(nameof(Agreement.Agreement.TeamId))]
    public virtual ICollection<Agreement.Agreement> Agreements { get; set; } = [];

    [PredictField(nameof(RoleTeam.TeamId))]
    public virtual ICollection<RoleTeam> RoleTeams { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;

    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => Name;

    public string ToDescription() => $"{Name} / {Description}";
}