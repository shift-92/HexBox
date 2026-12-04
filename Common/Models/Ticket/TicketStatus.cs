using Common.Interfaces.Models;

namespace Common.Models.Ticket;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read)]
public class TicketStatus : IModel, ISequence
{
    public const string OBJECT_TYPE = TICKET_STATUS;

    public const string OBJECT_NAME = TICKET_STATUS_NAME;
    public const string TITLE = "Статусы заявок";

    private const string OBJECT_ACCESS = TICKET_STATUS_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read)]
    [Key]
    public Guid Id { get; set; }

    [Display(Name = "Заявка")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read)]
    public Guid TicketId { get; set; }

    [Display(Name = "Дата")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    public DateTime DateTimeUtc { get; set; }

    [Display(Name = "Статус")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read)]
    public EnumTicketStatus Status { get; set; }

    [Display(Name = "Роль")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read)]
    public Guid? RoleId { get; set; }

    [Display(Name = "Пользователь")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read)]
    public Guid? UserId { get; set; }

    [Display(Name = "Комментарий")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? Comment { get; set; }

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [HistoryIgnore]
    public long SequenceId { get; set; }

    public virtual Ticket Ticket { get; set; } = null!;

    public virtual Role.Role? Role { get; set; }

    public virtual User.User? User { get; set; }

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;

    private string TicketKey => Ticket?.GetDisplayKey() ?? TicketId.ToString();

    public override string ToString() => ModelDescription.Join(TicketKey, ModelDescription.UtcTime(DateTimeUtc));

    public string ToDescription() => ModelDescription.Join(TicketKey, StatusName(Status), ModelDescription.UtcTime(DateTimeUtc));

    public static string StatusName(EnumTicketStatus status) => status switch
    {
        EnumTicketStatus.Create => "Создано",
        EnumTicketStatus.Project => "Проект",
        EnumTicketStatus.Open => "Открыто",
        EnumTicketStatus.InWork => "В работе",
        EnumTicketStatus.Completed => "Выполнено",
        EnumTicketStatus.NotCompleted => "Не выполнено",
        _ => "Неизвестно"
    };
}
