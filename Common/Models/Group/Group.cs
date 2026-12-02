using Common.Interfaces.Models;

namespace Common.Models.Group;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.History)]
public class Group : IModel, INameDescription, ISequence
{
    public const string OBJECT_TYPE = GROUP;

    public const string OBJECT_NAME = GROUP_NAME;
    public const string TITLE = "Группы";

    private const string OBJECT_ACCESS = GROUP_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Дата изменения")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write)]
    [Select(nameof(WhenChanged))]
    public DateTime WhenChanged { get; set; } = new DateTime(1990, 1, 1);

    [Display(Name = "Наименование")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(256, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [NotEmpty]
    [Select(nameof(Name))]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Description))]
    public string? Description { get; set; }

    [Display(Name = "Расположение")]
    [Access(OBJECT_ACCESS + "15" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(256, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(DistinguishedName))]
    public string DistinguishedName { get; set; } = string.Empty;

    [Display(Name = "Удален")]
    [Access(OBJECT_ACCESS + "17" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Select(nameof(Deleted))]
    public bool Deleted { get; set; }

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(SequenceId))]
    public long SequenceId { get; set; }

    [HistoryIgnore]
    [PredictField(nameof(RuleUserNet.GroupId))]
    public virtual ICollection<RuleUserNet> RuleUserNets { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Name;
    public string ToDescription() => ToString();
}