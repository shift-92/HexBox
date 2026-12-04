using Common.Interfaces.Models;

namespace Common.Models.Ticket;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read)]
public class Ticket : IModel, ISequence
{
    public const string OBJECT_TYPE = TICKET;

    public const string OBJECT_NAME = TICKET_NAME;
    public const string TITLE = "Заявки";

    private const string OBJECT_ACCESS = TICKET_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read)]
    [Key]
    public Guid Id { get; set; }

    [Display(Name = "Тип")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read)]
    public Guid TypeId { get; set; }

    [Display(Name = "Автор")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    public Guid UserId { get; set; }

    [Display(Name = "Тип объекта")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string MainObjectType { get; set; } = string.Empty;

    [Display(Name = "Ключ объекта")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read)]
    public Guid MainObjectKey { get; set; }

    [Display(Name = "Внешняя заявка")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? OuterKey { get; set; }

    [Display(Name = "Статус")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read)]
    public EnumTicketStatus Status { get; set; }

    [Display(Name = "Версия")]
    [Access(OBJECT_ACCESS + "7" + DOT, EnumLevelAccess.Read)]
    public int LastSequence { get; set; }

    [Display(Name = "Оригинальное состояние")]
    [Access(OBJECT_ACCESS + "8" + DOT, EnumLevelAccess.Read)]
    public string OriginalJson { get; set; } = string.Empty;

    [Display(Name = "Текущее состояние")]
    [Access(OBJECT_ACCESS + "9" + DOT, EnumLevelAccess.Read)]
    public string CurrentJson { get; set; } = string.Empty;

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read)]
    [HistoryIgnore]
    public long SequenceId { get; set; }

    public virtual TicketType Type { get; set; } = null!;

    public virtual User.User User { get; set; } = null!;

    public virtual ICollection<TicketStatus> Statuses { get; set; } = [];

    public virtual ICollection<TicketAction> Actions { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => Id.ToString();

    public string GetDisplayKey() => string.IsNullOrWhiteSpace(OuterKey) ? Id.ToString() : OuterKey;

    public string ToDescription() => ModelDescription.Join(GetDisplayKey(), Type?.Name);
}
