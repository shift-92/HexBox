using Common.Interfaces.Models;

namespace Common.Models.Rule;

[HistoryType(OBJECT_TYPE)]
[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination | EnumLevelAccess.TicketAddCoordination | EnumLevelAccess.TicketRemoveCoordination)]
public class RuleServerNet : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = RULE_SERVER_NET;

    public const string OBJECT_NAME = RULE_SERVER_NET_NAME;
    public const string TITLE = "Сетевые доступы";

    private const string OBJECT_ACCESS = RULE_SERVER_NET_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Источник")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [NotDefault]
    [MainObject(nameof(Source), AllowOutsideSnapshot = true)]
    [Select(nameof(SourceId))]
    public Guid? SourceId { get; set; }

    [Display(Name = "Назначение")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [NotDefault]
    [MainObject(nameof(Target), AllowOutsideSnapshot = true)]
    [Select(nameof(TargetId))]
    public Guid? TargetId { get; set; }

    [Display(Name = "Тип порта")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [Select(nameof(PortType))]
    public EnumPortType PortType { get; set; }

    [Display(Name = "Начало диапазона")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [Range(0, 65535, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(StartPort))]
    public int? StartPort { get; set; }

    [Display(Name = "Конец диапазона")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [Range(0, 65535, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(EndPort))]
    public int? EndPort { get; set; }

    [Display(Name = "Описание")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [StringLength(250, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Description))]
    public string? Description { get; set; }

    [Display(Name = "Срок доступа")]
    [Access(OBJECT_ACCESS + "7" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [Select(nameof(AccessPermission))]
    public DateOnly? AccessPermission { get; set; }

    [ExternalReference]
    [MainObject(nameof(ObjectSource))]
    [Display(Name = "Источник-подсеть")]
    [Access(OBJECT_ACCESS + "8" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [NotDefault]
    [Select(nameof(ObjectSourceId))]
    public Guid? ObjectSourceId { get; set; }

    [ExternalReference]
    [MainObject(nameof(ObjectTarget))]
    [Display(Name = "Назначение-подсеть")]
    [Access(OBJECT_ACCESS + "9" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [NotDefault]
    [Select(nameof(ObjectTargetId))]
    public Guid? ObjectTargetId { get; set; }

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

    public virtual Ip.Ip? Source { get; set; }
    public virtual Ip.Ip? Target { get; set; }

    public virtual RuleNetObject? ObjectSource { get; set; }
    public virtual RuleNetObject? ObjectTarget { get; set; }

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => NetworkDescriptions.Full.Format(this, shortLabel: true);
    public string ToDescription() => NetworkDescriptions.Full.Format(this);
}
