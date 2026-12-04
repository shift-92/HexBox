using Common.Interfaces.Models;

namespace Common.Models.Sys;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class FieldSetting : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = FIELD_SETTING;

    public const string OBJECT_NAME = FIELD_SETTING_NAME;

    public const string CATALOG_TITLE = "Настройки полей";

    private const string OBJECT_ACCESS = FIELD_SETTING_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Тип")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Type))]
    public string Type { get; set; } = string.Empty;

    [Display(Name = "Свойство")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Field))]
    public string Field { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(4000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Description))]
    public string? Description { get; set; }

    [Display(Name = "Заголовок")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(200, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Title))]
    public string? Title { get; set; }

    [Display(Name = "Порядок")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(Order))]
    public int? Order { get; set; }

    [Display(Name = "Ширина, пиксели")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(1, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(Width))]
    public int? Width { get; set; }

    [Display(Name = "Видимость столбца")]
    [Access(OBJECT_ACCESS + "7" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Select(nameof(Visible))]
    public bool? Visible { get; set; }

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

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => CATALOG_TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => ModelDescription.Join(Type, Field);
    public string ToDescription() => ToString();
}
