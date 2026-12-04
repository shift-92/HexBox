using Common.Interfaces.Models;

namespace Common.Models.ItSystem;

[HistoryType(OBJECT_TYPE)]
[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class ItSystemDependency : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = IT_SYSTEM_DEPENDENCY;

    public const string OBJECT_NAME = IT_SYSTEM_DEPENDENCY_NAME;
    public const string TITLE = "Серверные зависимости";

    private const string OBJECT_ACCESS = IT_SYSTEM_DEPENDENCY_ACCESS;

    [Select(nameof(Id))]
    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    public Guid Id { get; set; }

    [Select(nameof(ParentId))]
    [MainObject(nameof(Parent))]
    [Display(Name = "Родительская ИТ-система")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    public Guid ParentId { get; set; }

    [Select(nameof(ChildId))]
    [MainObject(nameof(Child))]
    [ExternalReference]
    [Display(Name = "Дочерняя ИТ-система")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    public Guid ChildId { get; set; }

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

    [HistoryIgnore]
    [Select(nameof(UserBy))]
    [Display(Name = "Автор")]
    [Access(OBJECT_ACCESS + "101" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public Guid UserBy { get; set; }

    [HistoryIgnore]
    [Select(nameof(ServiceBy))]
    [Display(Name = "Сервис")]
    [Access(OBJECT_ACCESS + "102" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public Guid? ServiceBy { get; set; }

    [HistoryIgnore]
    [Select(nameof(SequenceId))]
    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public long SequenceId { get; set; }

    public virtual ItSystem Parent { get; set; } = null!;
    public virtual ItSystem Child { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    private string? ParentLabel => ModelDescription.NameOrId(Parent?.Name, ParentId);
    private string? ChildLabel => ModelDescription.NameOrId(Child?.Name, ChildId);
    public override string ToString() => ModelDescription.Route(ParentLabel, ChildLabel);
    public string ToDescription() => FormatDescription(ParentLabel, ChildLabel);

    public static string FormatDescription(string? parent, string? child) => ModelDescription.Join(
        string.IsNullOrWhiteSpace(parent) ? null : $"Родитель: {parent}",
        string.IsNullOrWhiteSpace(child) ? null : $"Дочерняя система: {child}");
}
