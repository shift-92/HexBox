using Common.Interfaces.Models;

namespace Common.Models.Hardware;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class HardwareShd : IHardwareProfile, IAuditable, ISequence
{
    public const string OBJECT_TYPE = SHD;

    public const string OBJECT_NAME = SHD_NAME;
    public const string TITLE = "СХД";

    private const string OBJECT_ACCESS = SHD_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    [MainObject(nameof(Hardware))]
    public Guid Id { get; set; }

    // 1

    [Display(Name = "Ссылка на интерфейс")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [NotEmpty]
    [Select(nameof(ManagerLink))]
    public string ManagerLink { get; set; } = string.Empty;

    [Display(Name = "Объем полезный, Тб")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(RaidCapacity))]
    public int RaidCapacity { get; set; }

    [Display(Name = "Объем разрешенный, Тб")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(AllowCapacity))]
    public int AllowCapacity { get; set; }

    [Display(Name = "Тип дисков")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(DiskTypeId))]
    [MainObject(nameof(DiskType))]
    public Guid DiskTypeId { get; set; }

    [Display(Name = "Количество дисков")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(DiskCount))]
    public int DiskCount { get; set; }

    [Display(Name = "Тип raid")]
    [Access(OBJECT_ACCESS + "7" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(RaidId))]
    [MainObject(nameof(RaidType))]
    public Guid RaidId { get; set; }

    [Display(Name = "Емкость 1 диска, Тб")]
    [Access(OBJECT_ACCESS + "8" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0d, 99999999d, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(DiskSize))]
    public decimal DiskSize { get; set; }

    [Display(Name = "Тир")]
    [Access(OBJECT_ACCESS + "9" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(TierId))]
    [MainObject(nameof(Tier))]
    public Guid TierId { get; set; }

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
    public virtual ShdDiskType DiskType { get; set; } = null!;
    public virtual RaidType RaidType { get; set; } = null!;
    public virtual ShdTier Tier { get; set; } = null!;
    [PredictField(nameof(ShdLun.ShdId))]
    public virtual ICollection<ShdLun> Luns { get; set; } = [];
    [PredictField(nameof(Ip.Ip.ShdId))]
    public virtual ICollection<Ip.Ip> Ips { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Hardware?.Name ?? Id.ToString();
    public string ToDescription() => ModelDescription.Join(ToString(), Hardware?.InventoryNumber);
}
