using Common.Interfaces.Models;

namespace Common.Models.Shd;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class ShdLunCluster : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = SHD_LUN_CLUSTER;

    public const string OBJECT_NAME = SHD_LUN_CLUSTER_NAME;
    public const string TITLE = "Луны кластера";

    private const string OBJECT_ACCESS = SHD_LUN_CLUSTER_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Лун")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(LunId))]
    [MainObject(nameof(Lun))]
    public Guid LunId { get; set; }

    [Display(Name = "Кластер")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(ClusterId))]
    [MainObject(nameof(Cluster))]
    public Guid ClusterId { get; set; }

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

    public virtual ShdLun Lun { get; set; } = null!;

    public virtual VmVirtualizationCluster Cluster { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    private string? ClusterLabel => ModelDescription.NameOrId(Cluster?.Name, ClusterId);
    private string? LunLabel => ModelDescription.NameOrId(Lun?.Name, LunId);
    public override string ToString() => ClusterLabel is null && LunLabel is null ? Id.ToString() : ModelDescription.Join(ClusterLabel, LunLabel);
    public string ToDescription() => string.IsNullOrWhiteSpace(Lun?.Shd?.Hardware?.Name)
        ? ToString() : ModelDescription.Join(ClusterLabel, Lun.Shd.Hardware.Name, LunLabel);
}
