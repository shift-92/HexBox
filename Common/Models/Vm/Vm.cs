using Common.Interfaces.Models;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Common.Models.Vm;

[HistoryType(OBJECT_TYPE)]
[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination | EnumLevelAccess.TicketAddCoordination | EnumLevelAccess.TicketRemoveCoordination)]
public class Vm : IModel, INameDescription, IAuditable, ISequence
{
    public const string OBJECT_TYPE = VM;

    public const string OBJECT_NAME = VM_NAME;
    public const string TITLE = "Серверы";

    private const string OBJECT_ACCESS = VM_ACCESS;

    [Select(nameof(Id))]
    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    public Guid Id { get; set; }

    [Select(nameof(Name))]
    [Display(Name = "Наименование")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [NotEmpty]
    [Unique]
    public string Name { get; set; } = string.Empty;

    [Select(nameof(On))]
    [Display(Name = "вкл / выкл")]
    [BooleanLabels("вкл", "выкл")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    public bool On { get; set; }

    [Select(nameof(UsageId))]
    [Display(Name = "Тип эксплуатации")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Usage))]
    [ExternalReference]
    [NotDefault]
    public Guid? UsageId { get; set; }

    [Select(nameof(TypeId))]
    [Display(Name = "Тип сервера")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Type))]
    [ExternalReference]
    [NotDefault]
    public Guid TypeId { get; set; }

    [Select(nameof(VirtualizationClusterId))]
    [Display(Name = "Кластер виртуализации")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(VirtualizationCluster))]
    [ExternalReference]
    public Guid? VirtualizationClusterId { get; set; }

    [Select(nameof(ServerId))]
    [Display(Name = "Сервер")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Server))]
    [ExternalReference]
    public Guid? ServerId { get; set; }

    [Select(nameof(ItSystemId))]
    [Display(Name = "ИТ-система")]
    [Access(OBJECT_ACCESS + "9" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(ItSystem))]
    [ExternalReference]
    [NotDefault]
    public Guid ItSystemId { get; set; }

    [Select(nameof(OsId))]
    [Display(Name = "Операционная система")]
    [Access(OBJECT_ACCESS + "10" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Os))]
    [ExternalReference]
    [NotDefault]
    public Guid OsId { get; set; }

    [Select(nameof(CpuCores))]
    [Display(Name = "Количество ядер CPU")]
    [Access(OBJECT_ACCESS + "11" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    public int CpuCores { get; set; }

    [Select(nameof(RamMembers))]
    [Display(Name = "Количество RAM, ГБ")]
    [Access(OBJECT_ACCESS + "12" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    public int RamMembers { get; set; }

    [Select(nameof(CreateUtc))]
    [Display(Name = "Дата создания")]
    [Access(OBJECT_ACCESS + "13" + DOT, EnumLevelAccess.Read)]
    [HistoryIgnore]
    public DateTime CreateUtc { get; set; }

    [Select(nameof(UpdateUtc))]
    [Display(Name = "Дата изменения")]
    [Access(OBJECT_ACCESS + "14" + DOT, EnumLevelAccess.Read)]
    [HistoryIgnore]
    public DateTime UpdateUtc { get; set; }

    [Select(nameof(Reservation))]
    [Display(Name = "Фиксированная производительность")]
    [Access(OBJECT_ACCESS + "15" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    public bool Reservation { get; set; }

    [Select(nameof(Description))]
    [Display(Name = "Описание")]
    [Access(OBJECT_ACCESS + "16" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? Description { get; set; }

    [Select(nameof(FunctionId))]
    [Display(Name = "Функция")]
    [Access(OBJECT_ACCESS + "17" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Function))]
    [ExternalReference]
    [NotDefault]
    public Guid? FunctionId { get; set; }

    [Select(nameof(BackupTypeId))]
    [Display(Name = "Вариант резервного копирования")]
    [Access(OBJECT_ACCESS + "18" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(BackupType))]
    [ExternalReference]
    public Guid? BackupTypeId { get; set; }

    [Select(nameof(ClusterId))]
    [Display(Name = "Кластер")]
    [Access(OBJECT_ACCESS + "20" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [HistoryDeleteBehavior(ReferenceDeleteBehavior.SetNull)]
    [MainObject(nameof(Cluster))]
    public Guid? ClusterId { get; set; }

    [Display(Name = "Dns имя")]
    [Access(OBJECT_ACCESS + "21" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    //[DnsName]
    [Select(nameof(DnsName))]
    public string? DnsName { get; set; }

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

    public virtual Usage? Usage { get; set; }

    public virtual VmType Type { get; set; } = null!;

    public virtual VmVirtualizationCluster? VirtualizationCluster { get; set; }

    public virtual HardwareServer? Server { get; set; }

    public virtual ItSystem.ItSystem ItSystem { get; set; } = null!;

    public virtual Os Os { get; set; } = null!;

    public virtual VmFunction? Function { get; set; }

    public virtual BackupType? BackupType { get; set; }

    public virtual Cluster? Cluster { get; set; }
    [PredictField(nameof(VmOwner.VmId))]
    [HistoryIgnore]
    public virtual ICollection<VmOwner> Owners { get; set; } = [];

    [PredictField(nameof(VmDisk.VmId))]
    public virtual ICollection<VmDisk> Disks { get; set; } = [];

    [PredictField(nameof(Ip.Ip.VmId))]
    public virtual ICollection<Ip.Ip> Ips { get; set; } = [];

    [PredictField(nameof(VmAlias.VmId))]
    public virtual ICollection<VmAlias> Aliases { get; set; } = [];

    [PredictField(nameof(VmSoftware.VmId))]
    public virtual ICollection<VmSoftware> Softwares { get; set; } = [];

    [PredictField(nameof(VmAdmin.VmId))]
    public virtual ICollection<VmAdmin> Admins { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => Name;

    public string ToDescription() => $"{Name} / {Description}";
}
