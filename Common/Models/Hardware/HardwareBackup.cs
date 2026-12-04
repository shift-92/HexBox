using Common.Interfaces.Models;

namespace Common.Models.Hardware;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class HardwareBackup : IHardwareProfile, IAuditable, ISequence
{
    public const string OBJECT_TYPE = BACKUP;

    public const string OBJECT_NAME = BACKUP_NAME;
    public const string TITLE = "Серверы бэкапов";

    private const string OBJECT_ACCESS = BACKUP_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    [MainObject(nameof(Hardware))]
    public Guid Id { get; set; }

    // 1

    // 2

    [Display(Name = "Операционная система")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(OsId))]
    [MainObject(nameof(Os))]
    public Guid OsId { get; set; }

    [Display(Name = "Количество ядер")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(CpuCores))]
    public int CpuCores { get; set; }

    [Display(Name = "Объём памяти, Гб")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(RamMembers))]
    public int RamMembers { get; set; }

    [Display(Name = "Объём дисков системы, Гб")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0d, 99999999d, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(SystemDisk))]
    public decimal SystemDisk { get; set; }

    [Display(Name = "Объём дисков данных, Гб")]
    [Access(OBJECT_ACCESS + "7" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0d, 99999999d, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(DataDisk))]
    public decimal DataDisk { get; set; }

    // пул Бекапов

    [Display(Name = "Тип CPU")]
    [Access(OBJECT_ACCESS + "8" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(CpuTypeId))]
    [MainObject(nameof(CpuType))]
    public Guid CpuTypeId { get; set; }

    [Display(Name = "Тип RAM")]
    [Access(OBJECT_ACCESS + "9" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(RamTypeId))]
    [MainObject(nameof(RamType))]
    public Guid RamTypeId { get; set; }

    [Display(Name = "Количество дисков хранилища")]
    [Access(OBJECT_ACCESS + "10" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(DiskCount))]
    public int DiskCount { get; set; }

    [Display(Name = "Объём 1 диска, Гб")]
    [Access(OBJECT_ACCESS + "11" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(DiskCapacity))]
    public int DiskCapacity { get; set; }

    [Display(Name = "Тип raid")]
    [Access(OBJECT_ACCESS + "12" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(RaidId))]
    [MainObject(nameof(RaidType))]
    public Guid RaidId { get; set; }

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
    public virtual Os Os { get; set; } = null!;
    public virtual CpuType CpuType { get; set; } = null!;
    public virtual RamType RamType { get; set; } = null!;
    public virtual RaidType RaidType { get; set; } = null!;
    [PredictField(nameof(Ip.Ip.BackupId))]
    public virtual ICollection<Ip.Ip> Ips { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Hardware?.Name ?? Id.ToString();
    public string ToDescription() => ModelDescription.Join(ToString(), Hardware?.InventoryNumber);
}
