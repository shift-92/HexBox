using Common.Interfaces.Models;

namespace Common.Models.User;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.History)]
public class User : IModel, ISequence
{
    public const string OBJECT_TYPE = USER;

    public const string OBJECT_NAME = USER_NAME;
    public const string CATALOG_TITLE = "Пользователи";

    private const string OBJECT_ACCESS = USER_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Дата изменения")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    [Select(nameof(WhenChanged))]
    public DateTime WhenChanged { get; set; } = new DateTime(1990, 1, 1);

    [Display(Name = "Логин")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [NotEmpty]
    [Select(nameof(Login))]
    public string Login { get; set; } = string.Empty;

    [Display(Name = "Почта")]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(250, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Mail))]
    public string Mail { get; set; } = string.Empty;

    [Display(Name = "Фамилия")]
    [Access(OBJECT_ACCESS + "5" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(LastName))]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Имя")]
    [Access(OBJECT_ACCESS + "6" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(FirstName))]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "Отчество")]
    [Access(OBJECT_ACCESS + "7" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(MiddleName))]
    public string MiddleName { get; set; } = string.Empty;

    [Display(Name = "Должность")]
    [Access(OBJECT_ACCESS + "8" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(500, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Title))]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Подразделение")]
    [Access(OBJECT_ACCESS + "9" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(500, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(DepartmentName))]
    public string DepartmentName { get; set; } = string.Empty;

    [Display(Name = "Полное подразделение")]
    [Access(OBJECT_ACCESS + "10" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(DepartmentFullName))]
    public string DepartmentFullName { get; set; } = string.Empty;

    [Display(Name = "Руководитель")]
    [Access(OBJECT_ACCESS + "11" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(250, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Manager))]
    public string Manager { get; set; } = string.Empty;

    [Display(Name = "Телефон")]
    [Access(OBJECT_ACCESS + "12" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Telephone))]
    public string Telephone { get; set; } = string.Empty;

    [Display(Name = "Мобильный")]
    [Access(OBJECT_ACCESS + "13" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Mobile))]
    public string Mobile { get; set; } = string.Empty;

    [Display(Name = "Фото")]
    [Access(OBJECT_ACCESS + "14" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write)]
    [Select(nameof(Photo))]
    public byte[] Photo { get; set; } = [];

    [Display(Name = "Расположение")]
    [Access(OBJECT_ACCESS + "15" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [StringLength(250, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(DistinguishedName))]
    public string DistinguishedName { get; set; } = string.Empty;

    [Display(Name = "Отключен")]
    [Access(OBJECT_ACCESS + "16" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(Disable))]
    public bool Disable { get; set; } = true;

    [Display(Name = "Удален")]
    [Access(OBJECT_ACCESS + "17" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(Deleted))]
    public bool Deleted { get; set; }

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(SequenceId))]
    public long SequenceId { get; set; }

    [HistoryIgnore]
    [PredictField(nameof(VmOwner.UserId))]
    public virtual ICollection<VmOwner> VmOwners { get; set; } = [];

    public virtual ICollection<UserSetting> Settings { get; set; } = [];

    [HistoryIgnore]
    [PredictField(nameof(TeamOwner.UserId))]
    public virtual ICollection<TeamOwner> TeamOwners { get; set; } = [];

    [PredictField(nameof(TeamUser.UserId))]
    public virtual ICollection<TeamUser> TeamUsers { get; set; } = [];

    [HistoryIgnore]
    [PredictField(nameof(ItSystemOwner.UserId))]
    public virtual ICollection<ItSystemOwner> ItSystemOwners { get; set; } = [];

    [HistoryIgnore]
    [PredictField(nameof(ItSystemExploitationPerson.UserId))]
    public virtual ICollection<ItSystemExploitationPerson> ItSystemExploitationPersons { get; set; } = [];

    [HistoryIgnore]
    [PredictField(nameof(ItSystemArchitect.UserId))]
    public virtual ICollection<ItSystemArchitect> ItSystemArchitects { get; set; } = [];

    [HistoryIgnore]
    [PredictField(nameof(ItSystemAdministrator.UserId))]
    public virtual ICollection<ItSystemAdministrator> ItSystemAdministrators { get; set; } = [];

    public virtual ICollection<History.History> HistoryUsers { get; set; } = [];

    [HistoryIgnore]
    [PredictField(nameof(RoleUser.UserId))]
    public virtual ICollection<RoleUser> RoleUsers { get; set; } = [];

    public virtual ICollection<Ticket.Ticket> Tickets { get; set; } = [];

    public virtual ICollection<TicketStatus> TicketStatuses { get; set; } = [];

    public virtual ICollection<TicketAction> Actions { get; set; } = [];

    [HistoryIgnore]
    [PredictField(nameof(VmAdmin.UserId))]
    public virtual ICollection<VmAdmin> VmAdmins { get; set; } = [];

    public virtual ICollection<FeedBack> FeedBacks { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => CATALOG_TITLE;

    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => string.IsNullOrWhiteSpace(Login) ? Id.ToString() : Login;
    public static string FormatFullName(string? lastName, string? firstName, string? middleName) =>
        string.Join(" ", new[] { lastName, firstName, middleName }.Where(part => !string.IsNullOrWhiteSpace(part)));

    public string GetFullName() => FormatFullName(LastName, FirstName, MiddleName);

    public string ToDescription() => ModelDescription.Join(GetFullName(), Login, Mail);
}
