using Common.Interfaces;
using Common.Interfaces.Models;

namespace Common.Models.ItSystem;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.History)]

public class ItSystemAdministrator : IModel, /*IItSystemUser,*/ IAuditable, ISequence, IChildUser, IChildItSystem
{
    public const string OBJECT_TYPE = IT_SYSTEM_ADMINISTRATOR;

    public const string OBJECT_NAME = IT_SYSTEM_ADMINISTRATOR_NAME;
    public const string TITLE = "Администраторы ИТ системы";

    public const string OBJECT_ACCESS = IT_SYSTEM_ADMINISTRATOR_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "ИТ система")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read)]
    [NotDefault]
    [Select(nameof(ItSystemId))]
    [MainObject(nameof(ItSystem))]
    public Guid ItSystemId { get; set; }

    [Display(Name = "Пользователь")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    [NotDefault]
    [Select(nameof(UserId))]
    [MainObject(nameof(User))]
    public Guid UserId { get; set; }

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

    public virtual ItSystem ItSystem { get; set; } = null!;
    public virtual User.User User { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;

    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => ModelDescription.UserAssignment(ItSystem?.Name, ItSystemId, User, UserId);
    public string ToDescription() => ModelDescription.UserAssignment(ItSystem?.Name, ItSystemId, User, UserId, includeFullName: true);
}
