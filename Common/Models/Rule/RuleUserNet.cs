using Common.Interfaces.Models;

namespace Common.Models.Rule;

[HistoryType(OBJECT_TYPE)]
[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination | EnumLevelAccess.TicketAddCoordination | EnumLevelAccess.TicketRemoveCoordination)]
public class RuleUserNet : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = RULE_USER_NET;

    public const string OBJECT_NAME = RULE_USER_NET_NAME;
    public const string TITLE = "Группы доступов";

    private const string OBJECT_ACCESS = RULE_USER_NET_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "ИТ-система")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Add | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite)]
    [NotDefault]
    [MainObject(nameof(ItSystem))]
    [Select(nameof(ItSystemId))]
    public Guid ItSystemId { get; set; }

    [Display(Name = "Группа")]
    [MainObject(nameof(Group))]
    [ExternalReference]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Add | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite)]
    [NotDefault]
    [Select(nameof(GroupId))]
    public Guid GroupId { get; set; }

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

    [HistoryIgnore]
    [Display(Name = "Автор")]
    [Access(OBJECT_ACCESS + "101" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(UserBy))]
    public Guid UserBy { get; set; }

    [HistoryIgnore]
    [Display(Name = "Сервис")]
    [Access(OBJECT_ACCESS + "102" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(ServiceBy))]
    public Guid? ServiceBy { get; set; }

    [HistoryIgnore]
    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(SequenceId))]
    public long SequenceId { get; set; }

    public virtual ItSystem.ItSystem ItSystem { get; set; } = null!;

    public virtual Group.Group Group { get; set; } = null!;

    [PredictField(nameof(RuleUserNetAccess.UserNetId))]
    public virtual ICollection<RuleUserNetAccess> UserNetAccesses { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => NetworkDescriptions.Full.Format(this, shortLabel: true);
    public string ToDescription() => NetworkDescriptions.Full.Format(this);
}
