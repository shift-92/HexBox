using Common.Interfaces.Models;

namespace Common.Models.History;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read)]
public class HistoryValue : IModel, ISequence
{
    public const string OBJECT_TYPE = HISTORY_VALUE;

    public const string OBJECT_NAME = HISTORY_VALUE_NAME;
    public const string TITLE = "Значения истории изменений";

    private const string OBJECT_ACCESS = HISTORY_VALUE_ACCESS;

    [Key]
    public Guid Id { get; set; }

    [Display(Name = "История")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read)]
    public Guid HistoryId { get; set; }

    [Display(Name = "Свойство")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string Field { get; set; } = string.Empty;

    [Display(Name = "Значение")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read)]
    public string? Value { get; set; }

    [Display(Name = "Комментарий")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read)]
    public string? Comment { get; set; }

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public long SequenceId { get; set; }

    public virtual History History { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => ModelDescription.Join(HistoryId.ToString(), Field);
    public string ToDescription() => ModelDescription.Join(ToString(), Value);
}
