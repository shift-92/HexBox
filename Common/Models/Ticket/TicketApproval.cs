using Common.Interfaces.Models;

namespace Common.Models.Ticket;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class TicketApproval : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = TICKET_APPROVAL;

    public const string OBJECT_NAME = TICKET_APPROVAL_NAME;
    public const string TITLE = "Согласования заявок";

    private const string OBJECT_ACCESS = TICKET_APPROVAL_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Тип")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Select(nameof(TypeId))]
    [MainObject(nameof(Type))]
    public Guid TypeId { get; set; }

    [Display(Name = "Порядок")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Range(0, int.MaxValue, ErrorMessage = Errors.RANGE_FIELD)]
    [Select(nameof(Order))]
    public int Order { get; set; }

    [Display(Name = "Всегда")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Select(nameof(Always))]
    public bool Always { get; set; }

    [Display(Name = "Роль")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Select(nameof(RoleId))]
    [MainObject(nameof(Role))]
    public Guid RoleId { get; set; }

    [Display(Name = "Группа")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(GroupKey))]
    public string GroupKey { get; set; } = string.Empty;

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
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read)]
    [HistoryIgnore]
    [Select(nameof(SequenceId))]
    public long SequenceId { get; set; }

    public virtual TicketType Type { get; set; } = null!;

    public virtual Role.Role Role { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => ModelDescription.Join(ModelDescription.NameOrId(Type?.Name, TypeId),
        Order.ToString(), ModelDescription.NameOrId(Role?.Name, RoleId));

    public string ToDescription() => ToString();
}
