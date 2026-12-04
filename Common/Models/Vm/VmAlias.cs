using Common.Interfaces.Models;

namespace Common.Models.Vm;

[HistoryType(OBJECT_TYPE)]
[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination | EnumLevelAccess.TicketAddCoordination | EnumLevelAccess.TicketRemoveCoordination)]
public class VmAlias : IModel, IName, IAuditable, ISequence
{
    public const string OBJECT_TYPE = ALIAS;

    public const string OBJECT_NAME = ALIAS_NAME;
    public const string TITLE = "Алиасы";

    private const string OBJECT_ACCESS = ALIAS_ACCESS;

    [Select(nameof(Id))]
    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    public Guid Id { get; set; }

    [Select(nameof(Name))]
    [Display(Name = "Алиас")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string Name { get; set; } = string.Empty;

    [Select(nameof(VmId))]
    [Display(Name = "Виртуальная машина")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Vm))]
    [HistoryDeleteBehavior(ReferenceDeleteBehavior.Cascade)]
    public Guid? VmId { get; set; }

    [Select(nameof(ClusterId))]
    [Display(Name = "Кластер")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Cluster))]
    [HistoryDeleteBehavior(ReferenceDeleteBehavior.Cascade)]
    public Guid? ClusterId { get; set; }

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

    [Select(nameof(UserBy))]
    [Display(Name = "Автор")]
    [Access(OBJECT_ACCESS + "101" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [HistoryIgnore]
    public Guid UserBy { get; set; }

    [Select(nameof(ServiceBy))]
    [Display(Name = "Сервис")]
    [Access(OBJECT_ACCESS + "102" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [HistoryIgnore]
    public Guid? ServiceBy { get; set; }

    [Select(nameof(SequenceId))]
    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [HistoryIgnore]
    public long SequenceId { get; set; }

    public virtual Vm? Vm { get; set; }

    public virtual Cluster? Cluster { get; set; }

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => Name;

    public string ToDescription()
    {
        if (VmId.HasValue || Vm is not null) return ModelDescription.Join(Name, "ВМ", Vm?.Name);
        if (ClusterId.HasValue || Cluster is not null) return ModelDescription.Join(Name, "Кластер", Cluster?.Name);
        return Name;
    }
}
