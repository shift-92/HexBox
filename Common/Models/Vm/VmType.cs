using Common.Interfaces.Models;
using System.ComponentModel.DataAnnotations.Schema;

namespace Common.Models.Vm;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class VmType : IModel, INameDescription, IAuditable, ISequence
{
    public const string OBJECT_TYPE = VM_TYPE;

    public const string OBJECT_NAME = VM_TYPE_NAME;
    public const string TITLE = "Типы серверов";

    private const string OBJECT_ACCESS = VM_TYPE_ACCESS;

    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Имя")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(25, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [NotEmpty]
    [Unique]
    [Select(nameof(Name))]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Description))]
    public string? Description { get; set; }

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

    [PredictField(nameof(Vm.TypeId))]
    public virtual ICollection<Vm> Vms { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;

    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => Name;

    public string ToDescription() => $"{Name} / {Description}";
}