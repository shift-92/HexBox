using Common.Interfaces.Models;

namespace Common.Models.Ip;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.History)]
public class Subnet : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = SUBNET;

    public const string OBJECT_NAME = SUBNET_NAME;
    public const string TITLE = "Подсети";

    private const string OBJECT_ACCESS = SUBNET_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Подсеть")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [StringLength(18, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Subnet]
    [NotEmpty]
    [Unique]
    [Select(nameof(Mask))]
    public string Mask { get; set; } = string.Empty;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    [Select(nameof(Key))]
    public long Key { get; set; }

    [Display(Name = "Начало диапазона")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read)]
    [Select(nameof(Start))]
    public long Start { get; set; }

    [Display(Name = "Конец диапазона")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read)]
    [Select(nameof(End))]
    public long End { get; set; }

    [Display(Name = "Зона безопасности")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [NotDefault]
    [MainObject(nameof(Vrf))]
    [Select(nameof(VrfId))]
    public Guid? VrfId { get; set; }

    [Display(Name = "Статус")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(Status))]
    public EnumSubnetStatus Status { get; set; }

    [Display(Name = "Описание")]
    [Access(OBJECT_ACCESS + "7" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Description))]
    public string? Description { get; set; }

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

    public virtual Vrf? Vrf { get; set; }
    [PredictField(nameof(RuleNetObjectSubnet.SubnetId))]
    public virtual ICollection<RuleNetObjectSubnet> NetObjects { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Mask;
    public string ToDescription() => ModelDescription.Join(Mask, Description);
}
