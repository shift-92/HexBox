using Common.Interfaces.Models;
using System.Diagnostics.Metrics;
using System.Net.Sockets;

namespace Common.Models.Ip;

[HistoryType(OBJECT_TYPE)]
[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination | EnumLevelAccess.TicketAddCoordination | EnumLevelAccess.TicketRemoveCoordination)]
public class Ip : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = IP;

    public const string OBJECT_NAME = IP_NAME;
    public const string TITLE = "IP адреса";

    private const string OBJECT_ACCESS = IP_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Ip")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [StringLength(15, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [IpAddress]
    [NotEmpty]
    [Select(nameof(Address))]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Значение")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    [HistoryIgnore]
    [Select(nameof(Value))]
    public long Value { get; set; }

    [Display(Name = "Тип")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Type))]
    [ExternalReference]
    [NotDefault]
    [Select(nameof(TypeId))]
    public Guid TypeId { get; set; }

    [Display(Name = "Заявка")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [MainObject(nameof(Ticket))]
    [HistoryIgnore]
    [Select(nameof(TicketId))]
    public Guid? TicketId { get; set; }

    [Display(Name = "Сервер")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [MainObject(nameof(Server))]
    [ExternalReference]
    [Select(nameof(ServerId))]
    public Guid? ServerId { get; set; }

    [Display(Name = "Бекап")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [MainObject(nameof(Backup))]
    [ExternalReference]
    [Select(nameof(BackupId))]
    public Guid? BackupId { get; set; }

    [Display(Name = "СХД")]
    [Access(OBJECT_ACCESS + "7" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [MainObject(nameof(Shd))]
    [ExternalReference]
    [Select(nameof(ShdId))]
    public Guid? ShdId { get; set; }

    [Display(Name = "Коммутатор")]
    [Access(OBJECT_ACCESS + "8" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [MainObject(nameof(San))]
    [ExternalReference]
    [Select(nameof(SanId))]
    public Guid? SanId { get; set; }

    [Display(Name = "ВМ")]
    [Access(OBJECT_ACCESS + "9" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Vm))]
    [HistoryDeleteBehavior(ReferenceDeleteBehavior.Cascade)]
    [Select(nameof(VmId))]
    public Guid? VmId { get; set; }

    [Display(Name = "Кластер")]
    [Access(OBJECT_ACCESS + "10" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketWriteCoordination)]
    [MainObject(nameof(Cluster))]
    [HistoryDeleteBehavior(ReferenceDeleteBehavior.Cascade)]
    [Select(nameof(ClusterId))]
    public Guid? ClusterId { get; set; }

    [Display(Name = "Другое оборудование")]
    [Access(OBJECT_ACCESS + "11" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [MainObject(nameof(Other))]
    [ExternalReference]
    [Select(nameof(OtherId))]
    public Guid? OtherId { get; set; }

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
    [HistoryIgnore]
    [Select(nameof(UserBy))]
    public Guid UserBy { get; set; }

    [Display(Name = "Сервис")]
    [Access(OBJECT_ACCESS + "102" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [HistoryIgnore]
    [Select(nameof(ServiceBy))]
    public Guid? ServiceBy { get; set; }

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [HistoryIgnore]
    [Select(nameof(SequenceId))]
    public long SequenceId { get; set; }

    public virtual IpType Type { get; set; } = null!;
    public virtual Ticket.Ticket? Ticket { get; set; } = null!;
    public virtual HardwareServer? Server { get; set; }
    public virtual HardwareBackup? Backup { get; set; }
    public virtual HardwareShd? Shd { get; set; }
    public virtual HardwareSan? San { get; set; }
    public virtual Vm.Vm? Vm { get; set; }
    public virtual Cluster? Cluster { get; set; }
    public virtual HardwareOther? Other { get; set; } = null!;
    [PredictField(nameof(RuleServerNet.SourceId))]
    public virtual ICollection<RuleServerNet> ServerNetSources { get; set; } = [];
    [PredictField(nameof(RuleServerNet.TargetId))]
    public virtual ICollection<RuleServerNet> ServerNetTargets { get; set; } = [];
    [PredictField(nameof(RuleExternalNet.IpId))]
    public virtual ICollection<RuleExternalNet> ExternalNets { get; set; } = [];
    [PredictField(nameof(RuleUserNetAccess.IpId))]
    public virtual ICollection<RuleUserNetAccess> UserNetAccesses { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Address;
    public string ToDescription() => NetworkDescriptions.Full.Format(this);
}
