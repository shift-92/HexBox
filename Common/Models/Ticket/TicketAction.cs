using Common.Interfaces.Models;

namespace Common.Models.Ticket;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read)]
public class TicketAction : IModel, ISequence
{
    public const string OBJECT_TYPE = TICKET_ACTION;

    public const string OBJECT_NAME = TICKET_ACTION_NAME;
    public const string TITLE = OBJECT_NAME;

    private const string OBJECT_ACCESS = TICKET_ACTION_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read)]
    [Key]
    public Guid Id { get; set; }

    [Display(Name = "Заявка")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read)]
    public Guid TicketId { get; set; }

    [Display(Name = "Версия")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    public int Sequence { get; set; }

    [Display(Name = "Автор")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read)]
    public Guid UserId { get; set; }

    [Display(Name = "Дата")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read)]
    public DateTime DateTimeUtc { get; set; }

    [Display(Name = "Запрос")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read)]
    public string RequestJson { get; set; } = string.Empty;

    [Display(Name = "Действие")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read)]
    public string ActionJson { get; set; } = string.Empty;

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read)]
    [HistoryIgnore]
    public long SequenceId { get; set; }

    public virtual Ticket Ticket { get; set; } = null!;

    public virtual User.User User { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => ModelDescription.Join(Ticket?.GetDisplayKey() ?? TicketId.ToString(), Sequence.ToString());

    public string ToDescription() => ToString();
}
