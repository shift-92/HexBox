using Common.Interfaces.Models;

namespace Common.Models.Shd;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class ShdLun : IModel, IName, IAuditable, ISequence
{
    public const string OBJECT_TYPE = LUN;

    public const string OBJECT_NAME = LUN_NAME;
    public const string TITLE = "Луны";

    private const string OBJECT_ACCESS = LUN_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Имя луна")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [NotEmpty]
    [Unique]
    [Select(nameof(Name))]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "СХД")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(ShdId))]
    [MainObject(nameof(Shd))]
    public Guid ShdId { get; set; }

    [Display(Name = "Объем диска на массиве, Гб")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(Capacity))]
    public int Capacity { get; set; }

    [Display(Name = "sDRS")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(StorageDrs))]
    public string? StorageDrs { get; set; }

    [Display(Name = "Политика")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Policy))]
    public string? Policy { get; set; }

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

    public virtual HardwareShd Shd { get; set; } = null!;
    [PredictField(nameof(VmDisk.LunId))]
    public virtual ICollection<VmDisk> Disks { get; set; } = [];
    [HistoryIgnore]
    [PredictField(nameof(ShdLunCluster.LunId))]
    public virtual ICollection<ShdLunCluster> Clusters { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Name;
    public string ToDescription() => ModelDescription.Join(Shd?.Hardware?.Name, Name);
}
