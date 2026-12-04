using Common.Interfaces.Models;

namespace Common.Models.Vm;

[HistoryType(OBJECT_TYPE)]
[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination | EnumLevelAccess.TicketAddCoordination | EnumLevelAccess.TicketRemoveCoordination)]
public class VmDisk : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = VM_DISK;

    public const string OBJECT_NAME = VM_DISK_NAME;
    public const string TITLE = "Виртуальные диски";

    private const string OBJECT_ACCESS = VM_DISK_ACCESS;

    [Select(nameof(Id))]
    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    public Guid Id { get; set; }

    [Select(nameof(VmId))]
    [Display(Name = "Виртуальная машина")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Vm))]
    [HistoryDeleteBehavior(ReferenceDeleteBehavior.Cascade)]
    [NotDefault]
    public Guid VmId { get; set; }

    [Select(nameof(LunId))]
    [Display(Name = "Лун")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Lun))]
    [ExternalReference]
    [NotDefault]
    public Guid LunId { get; set; }

    [Select(nameof(Number))]
    [Display(Name = "Диск в vSphere")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string Number { get; set; } = string.Empty;

    [Select(nameof(Capacity))]
    [Display(Name = "Объем, Гб")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    public int Capacity { get; set; }

    [Select(nameof(Mount))]
    [Display(Name = "Точка монтирования")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string Mount { get; set; } = string.Empty;

    [Select(nameof(Limit))]
    [Display(Name = "Лимит")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    public int Limit { get; set; }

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

    public virtual Vm Vm { get; set; } = null!;

    public virtual ShdLun Lun { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => ModelDescription.Join(
        ModelDescription.NameOrId(Vm?.Name, VmId), ModelDescription.NameOrId(Lun?.Name, LunId), Number);

    public string ToDescription() => ModelDescription.Join(ToString(), Mount);
}
