using System.ComponentModel.DataAnnotations.Schema;
using Common.Interfaces.Models;

namespace Common.Models.Hardware;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class HardwareMain : IModel, INameDescription, IAuditable, ISequence
{
    public const string OBJECT_TYPE = HARDWARE;

    public const string OBJECT_NAME = HARDWARE_NAME;
    public const string TITLE = "Оборудование";

    private const string OBJECT_ACCESS = HARDWARE_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Имя")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(30, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [NotEmpty]
    [NetworkName]
    [Unique]
    [Select(nameof(Name))]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Режим эксплуатации")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(UsageTypeId))]
    [MainObject(nameof(UsageType))]
    public Guid UsageTypeId { get; set; }

    [Display(Name = "Площадка")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(SiteId))]
    [MainObject(nameof(Site))]
    public Guid SiteId { get; set; }

    [Display(Name = "Стойка")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(10, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Rack))]
    public string? Rack { get; set; }

    [Display(Name = "Юнит")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(10, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(RackUnit))]
    public string? RackUnit { get; set; }

    [Display(Name = "Уточнение размещения")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(10, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(RackDetail))]
    public string? RackDetail { get; set; }

    [Display(Name = "Модель")]
    [Access(OBJECT_ACCESS + "7" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(ModelId))]
    [MainObject(nameof(Model))]
    public Guid ModelId { get; set; }

    [Display(Name = "Серийный номер")]
    [Access(OBJECT_ACCESS + "8" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(SerialNumber))]
    public string? SerialNumber { get; set; }

    [Display(Name = "Инвентарный номер")]
    [Access(OBJECT_ACCESS + "9" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(InventoryNumber))]
    public string? InventoryNumber { get; set; }

    [Display(Name = "Дата ввода в эксплуатацию")]
    [Access(OBJECT_ACCESS + "10" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Select(nameof(StartUsageDate))]
    public DateOnly? StartUsageDate { get; set; }

    [Display(Name = "Договор закупки")]
    [Access(OBJECT_ACCESS + "11" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(PurchaseId))]
    [MainObject(nameof(Purchase))]
    public Guid? PurchaseId { get; set; }

    [Display(Name = "Договор поддержки")]
    [Access(OBJECT_ACCESS + "12" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(SupportId))]
    [MainObject(nameof(Support))]
    public Guid? SupportId { get; set; }

    [Display(Name = "Тип поддержки")]
    [Access(OBJECT_ACCESS + "13" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(SupportTypeId))]
    [MainObject(nameof(SupportType))]
    public Guid? SupportTypeId { get; set; }

    [Display(Name = "Дата окончания поддержки")]
    [Access(OBJECT_ACCESS + "14" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Select(nameof(EndSupportDate))]
    public DateOnly? EndSupportDate { get; set; }

    [Display(Name = "Примечания")]
    [Access(OBJECT_ACCESS + "15" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Description))]
    public string? Description { get; set; }

    [Display(Name = "Ответственная команда")]
    [Access(OBJECT_ACCESS + "16" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(TeamId))]
    [MainObject(nameof(Team))]
    public Guid? TeamId { get; set; }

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
    [InverseProperty(nameof(HardwareBackup.Hardware))]
    public virtual HardwareBackup? Backup { get; set; }
    [InverseProperty(nameof(HardwareOther.Hardware))]
    public virtual HardwareOther? Other { get; set; }
    [InverseProperty(nameof(HardwareSan.Hardware))]
    public virtual HardwareSan? San { get; set; }
    [InverseProperty(nameof(HardwareServer.Hardware))]
    public virtual HardwareServer? Server { get; set; }
    [InverseProperty(nameof(HardwareShd.Hardware))]
    public virtual HardwareShd? Shd { get; set; }

    public virtual HardwareUsageType UsageType { get; set; } = null!;
    public virtual Site Site { get; set; } = null!;
    public virtual HardwareModel Model { get; set; } = null!;
    public virtual Agreement.Agreement Purchase { get; set; } = null!;
    public virtual Agreement.Agreement Support { get; set; } = null!;
    public virtual SupportType SupportType { get; set; } = null!;
    public virtual Team.Team Team { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Name;
    public string ToDescription() => $"{Name} / {Description}";
}