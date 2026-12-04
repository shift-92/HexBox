using Common.Interfaces.Models;

namespace Common.Models.History;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read)]
public class History : IModel, ISequence
{
    public const string OBJECT_TYPE = HISTORY;

    public const string OBJECT_NAME = HISTORY_NAME;
    public const string TITLE = OBJECT_NAME;

    private const string OBJECT_ACCESS = HISTORY_ACCESS;

    [Key]
    public Guid Id { get; set; }

    [Display(Name = "Дата")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read)]
    public DateTime DateTimeUtc { get; set; }

    [Display(Name = "Сервис")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    public Guid? ServiceId { get; set; }

    [Display(Name = "Пользователь")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read)]
    public Guid UserId { get; set; }

    [Display(Name = "Тип главного объекта")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? MainType { get; set; }

    [Display(Name = "Ключ главного объекта")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? MainKey { get; set; }

    [Display(Name = "Тип объекта")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string Type { get; set; } = string.Empty;

    [Display(Name = "Ключ объекта")]
    [Access(OBJECT_ACCESS + "7" + DOT, EnumLevelAccess.Read)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string Key { get; set; } = string.Empty;

    [Display(Name = "Тип изменения")]
    [Access(OBJECT_ACCESS + "8" + DOT, EnumLevelAccess.Read)]
    public EnumHistoryType Action { get; set; }

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public long SequenceId { get; set; }

    public virtual Service.Service? Service { get; set; }
    public virtual User.User User { get; set; } = null!;
    public virtual ICollection<HistoryValue> Values { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    private string ObjectLabel => $"{Type} {Key}".Trim();
    public override string ToString() => ModelDescription.Join(ObjectLabel, ModelDescription.UtcTime(DateTimeUtc));
    public string ToDescription() => ModelDescription.Join(ObjectLabel, ActionTitle(Action), ModelDescription.UtcTime(DateTimeUtc));

    public static string ActionTitle(EnumHistoryType action) => action switch
    {
        EnumHistoryType.Add => "Создание",
        EnumHistoryType.Update => "Изменение",
        EnumHistoryType.Delete => "Удаление",
        _ => action.ToString()
    };
}
