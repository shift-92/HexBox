using Common.Interfaces.Models;

namespace Common.Models.ItSystem;

[HistoryType(OBJECT_TYPE)]
[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketAddCoordination | EnumLevelAccess.TicketRemoveCoordination | EnumLevelAccess.TicketWriteCoordination)]
public class ItSystemTeam : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = IT_SYSTEM_TEAM;

    public const string OBJECT_NAME = IT_SYSTEM_TEAM_NAME;
    public const string TITLE = "Команды ИС";

    private const string OBJECT_ACCESS = IT_SYSTEM_TEAM_ACCESS;

    [Select(nameof(Id))]
    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    public Guid Id { get; set; }

    [Select(nameof(ItSystemId))]
    [MainObject(nameof(ItSystem))]
    [Display(Name = "ИТ система")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketWriteCoordination)]
    [NotDefault]
    public Guid ItSystemId { get; set; }

    [Select(nameof(TeamId))]
    [MainObject(nameof(Team))]
    [ExternalReference]
    [Display(Name = "Команда")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketWriteCoordination)]
    [NotDefault]
    public Guid TeamId { get; set; }

    [HistoryIgnore]
    [Select(nameof(UserBy))]
    [Display(Name = "Автор")]
    [Access(OBJECT_ACCESS + "101" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public Guid UserBy { get; set; }

    [HistoryIgnore]
    [Select(nameof(ServiceBy))]
    [Display(Name = "Сервис")]
    [Access(OBJECT_ACCESS + "102" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public Guid? ServiceBy { get; set; }

    [HistoryIgnore]
    [Select(nameof(SequenceId))]
    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public long SequenceId { get; set; }

    public virtual ItSystem ItSystem { get; set; } = null!;
    public virtual Team.Team Team { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Id.ToString();
    public string ToDescription() => ToString();
}
