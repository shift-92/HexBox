using Common.Interfaces.Models;

namespace Common.Models.Hardware;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class HardwareOther : IHardwareProfile, IAuditable, ISequence
{
    public const string OBJECT_TYPE = HARDWARE_OTHER;

    public const string OBJECT_NAME = HARDWARE_OTHER_NAME;
    public const string TITLE = "Другое оборудование";

    private const string OBJECT_ACCESS = HARDWARE_OTHER_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    [MainObject(nameof(Hardware))]
    public Guid Id { get; set; }

    [Display(Name = "Операционная система")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(OsId))]
    [MainObject(nameof(Os))]
    public Guid? OsId { get; set; }

    [Display(Name = "Количество ядер")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(CpuCores))]
    public int? CpuCores { get; set; }

    [Display(Name = "Объём памяти, Гб")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(RamMembers))]
    public int? RamMembers { get; set; }

    [Display(Name = "Объём дисков, Тб")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0d, 99999999d, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(Disk))]
    public decimal? Disk { get; set; }

    [Display(Name = "Тип CPU")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(CpuTypeId))]
    [MainObject(nameof(CpuType))]
    public Guid? CpuTypeId { get; set; }

    [Display(Name = "Тип RAM")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(RamTypeId))]
    [MainObject(nameof(RamType))]
    public Guid? RamTypeId { get; set; }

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

    public virtual HardwareMain Hardware { get; set; } = null!;
    public virtual Os? Os { get; set; }
    public virtual CpuType? CpuType { get; set; }
    public virtual RamType? RamType { get; set; }
    [PredictField(nameof(Ip.Ip.OtherId))]
    public virtual ICollection<Ip.Ip> Ips { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Hardware?.Name ?? Id.ToString();
    public string ToDescription() => ModelDescription.Join(ToString(), Hardware?.InventoryNumber);
}
