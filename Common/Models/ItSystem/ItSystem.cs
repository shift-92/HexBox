using Common.Interfaces.Models;

namespace Common.Models.ItSystem;

[HistoryType(OBJECT_TYPE)]
[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination | EnumLevelAccess.TicketAddCoordination | EnumLevelAccess.TicketRemoveCoordination)]
public class ItSystem : IModel, INameDescription, IAuditable, ISequence
{
    public const string OBJECT_TYPE = IT_SYSTEM;

    public const string OBJECT_NAME = IT_SYSTEM_NAME;
    public const string TITLE = "ИТ системы";

    private const string OBJECT_ACCESS = IT_SYSTEM_ACCESS;
    [Key]
    [Display(Name = "Ключ")]
    [Select(nameof(Id))]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [NotDefault]
    public Guid Id { get; set; }

    [Display(Name = "Ключ")]
    [Select(nameof(Key))]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [NotDefault]
    public long Key { get; set; }

    [Display(Name = "Наименование")]
    [Select(nameof(Name))]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [NotEmpty]
    [Unique]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [Select(nameof(Description))]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? Description { get; set; }

    [Display(Name = "Удалено")]
    [Select(nameof(Deleted))]
    [Access(OBJECT_ACCESS + "4" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    public bool Deleted { get; set; }

    // 5

    // 6

    // 7

    [Display(Name = "Ссылка на паспорт системы")]
    [Select(nameof(Passport))]
    [Access(OBJECT_ACCESS + "8" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Url(ErrorMessage = Errors.URL_NAME_FIELD)]
    public string? Passport { get; set; }
    [Display(Name = "Ссылка на тест-кейс")]
    [Select(nameof(SmokeTest))]
    [Access(OBJECT_ACCESS + "9" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Url(ErrorMessage = Errors.URL_NAME_FIELD)]
    public string? SmokeTest { get; set; }

    // далее из jira просто как текст

    [Display(Name = "Тип лицензии")]
    [Select(nameof(License))]
    [Access(OBJECT_ACCESS + "10" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? License { get; set; }

    [Display(Name = "РБП")]
    [Select(nameof(RBP))]
    [Access(OBJECT_ACCESS + "11" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? RBP { get; set; }

    [Display(Name = "Целевой статус")]
    [Select(nameof(TargetStatus))]
    [Access(OBJECT_ACCESS + "12" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? TargetStatus { get; set; }

    [Display(Name = "Жизненный цикл")]
    [Select(nameof(LifeCycle))]
    [Access(OBJECT_ACCESS + "13" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? LifeCycle { get; set; }

    [Display(Name = "Команда")]
    [Select(nameof(Team))]
    [Access(OBJECT_ACCESS + "14" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? Team { get; set; }

    [Display(Name = "Направление разработки")]
    [Select(nameof(DevelopmentDirection))]
    [Access(OBJECT_ACCESS + "15" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? DevelopmentDirection { get; set; }

    [Display(Name = "Ресурсный пул")]
    [Select(nameof(ResourcePool))]
    [Access(OBJECT_ACCESS + "16" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? ResourcePool { get; set; }

    [Display(Name = "Целевое приложение")]
    [Select(nameof(TargetApplication))]
    [Access(OBJECT_ACCESS + "17" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? TargetApplication { get; set; }

    [Display(Name = "Класс критичности")]
    [Select(nameof(CriticalityClass))]
    [Access(OBJECT_ACCESS + "18" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? CriticalityClass { get; set; }

    [Display(Name = "Технологические окна")]
    [Select(nameof(TechnologicalWindows))]
    [Access(OBJECT_ACCESS + "19" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? TechnologicalWindows { get; set; }

    [Display(Name = "Платформа для БОС")]
    [Select(nameof(BOS))]
    [Access(OBJECT_ACCESS + "20" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? BOS { get; set; }

    [Display(Name = "ЦОД")]
    [Select(nameof(COD))]
    [Access(OBJECT_ACCESS + "21" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? COD { get; set; }

    [Display(Name = "Ссылка в Marlin")]
    [Select(nameof(MarlinUrl))]
    [Access(OBJECT_ACCESS + "22" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? MarlinUrl { get; set; }

    [Display(Name = "Стек приложения")]
    [Select(nameof(Stack))]
    [Access(OBJECT_ACCESS + "23" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? Stack { get; set; }

    [Display(Name = "Сертификат")]
    [Select(nameof(Certificate))]
    [Access(OBJECT_ACCESS + "24" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? Certificate { get; set; }

    [Display(Name = "URL приложения")]
    [Select(nameof(URL))]
    [Access(OBJECT_ACCESS + "25" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(1000, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? URL { get; set; }

    [Display(Name = "Конечные пользователи")]
    [Select(nameof(EndUsers))]
    [Access(OBJECT_ACCESS + "26" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(200, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? EndUsers { get; set; }

    [Display(Name = "Статус мониторинга")]
    [Select(nameof(Monitoring))]
    [Access(OBJECT_ACCESS + "27" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(200, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? Monitoring { get; set; }

    [Display(Name = "Внешний / Внутренний сервис")]
    [Select(nameof(TypeService))]
    [Access(OBJECT_ACCESS + "28" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(200, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? TypeService { get; set; }

    [Display(Name = "Архитектурная схема")]
    [Select(nameof(Schema))]
    [Access(OBJECT_ACCESS + "29" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History | EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketWriteCoordination)]
    [StringLength(200, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? Schema { get; set; }

    [Display(Name = "Краткое наименование")]
    [Select(nameof(ShortName))]
    [Access(OBJECT_ACCESS + "30" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History | EnumLevelAccess.TicketRead)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    public string? ShortName { get; set; }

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
    [Select(nameof(UserBy))]
    [Access(OBJECT_ACCESS + "101" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [HistoryIgnore]
    public Guid UserBy { get; set; }

    [Display(Name = "Сервис")]
    [Select(nameof(ServiceBy))]
    [Access(OBJECT_ACCESS + "102" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [HistoryIgnore]
    public Guid? ServiceBy { get; set; }

    [Display(Name = "Последовательность")]
    [Select(nameof(SequenceId))]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [HistoryIgnore]
    public long SequenceId { get; set; }

    [PredictField(nameof(ItSystemDependency.ParentId))]
    [HistoryIgnore]
    public virtual ICollection<ItSystemDependency> ServerDependencies { get; set; } = [];

    [PredictField(nameof(ItSystemDependency.ChildId))]
    [HistoryIgnore]
    public virtual ICollection<ItSystemDependency> ParentDependencies { get; set; } = [];

    [PredictField(nameof(ItSystemTeam.ItSystemId))]
    [HistoryIgnore]
    public virtual ICollection<ItSystemTeam> Teams { get; set; } = [];

    [PredictField(nameof(ItSystemOwner.ItSystemId))]
    [HistoryIgnore]
    public virtual List<ItSystemOwner> Owners { get; set; } = [];

    [PredictField(nameof(ItSystemExploitationPerson.ItSystemId))]
    [HistoryIgnore]
    public virtual ICollection<ItSystemExploitationPerson> ExploitationPersons { get; set; } = [];

    [PredictField(nameof(ItSystemAdministrator.ItSystemId))]
    [HistoryIgnore]
    public virtual ICollection<ItSystemAdministrator> Administrators { get; set; } = [];

    [PredictField(nameof(ItSystemArchitect.ItSystemId))]
    [HistoryIgnore]
    public virtual ICollection<ItSystemArchitect> Architects { get; set; } = [];

    [PredictField(nameof(Vm.Vm.ItSystemId))]
    public virtual ICollection<Vm.Vm> Vms { get; set; } = [];

    [PredictField(nameof(RuleUserNet.ItSystemId))]
    public virtual ICollection<RuleUserNet> RuleUserNets { get; set; } = [];

    [PredictField(nameof(Cluster.ItSystemId))]
    public virtual ICollection<Cluster> Clusters { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Name;
    public string ToDescription() => $"{Name} / {Description}";
}
