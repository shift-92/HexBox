using Common.Interfaces.Models;

namespace Common.Models.Sys;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Add)]
public class FeedBack : IModel
{
    public const string OBJECT_TYPE = FEED_BACK;

    public const string OBJECT_NAME = FEED_BACK_NAME;
    public const string TITLE = OBJECT_NAME;

    private const string OBJECT_ACCESS = FEED_BACK_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read)]
    [Key]
    public Guid Id { get; set; }

    [Display(Name = "Дата")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read)]
    public DateTime DateTimeUtc { get; set; }

    [Display(Name = "Пользователь")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    public Guid UserId { get; set; }

    [Display(Name = "Страница")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string Url { get; set; } = string.Empty;

    [Display(Name = "Сообщение")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read)]
    public string Message { get; set; } = string.Empty;

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public long SequenceId { get; set; }

    public virtual User.User User { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString()
    {
        var author = User?.GetFullName();
        if (string.IsNullOrWhiteSpace(author)) author = User?.Login;
        if (string.IsNullOrWhiteSpace(author)) author = UserId == Guid.Empty ? null : UserId.ToString();
        return ModelDescription.Join(ModelDescription.UtcTime(DateTimeUtc), author);
    }

    public string ToDescription() => ToString();
}
