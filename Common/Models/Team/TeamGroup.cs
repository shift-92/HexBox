using Common.Interfaces.Models;

namespace Common.Models.Team;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class TeamGroup : IModel, IName, ISequence
{
    public const string OBJECT_TYPE = TEAM_GROUP;

    public const string OBJECT_NAME = TEAM_GROUP_NAME;
    public const string TITLE = "Группы команд";

    private const string OBJECT_ACCESS = TEAM_GROUP_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Дата изменения")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read)]
    [Select(nameof(UpdatedUtc))]
    public DateTime UpdatedUtc { get; set; }

    [Display(Name = "Имя")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    [StringLength(100, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Name))]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(SequenceId))]
    public long SequenceId { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    [HistoryIgnore]
    [PredictField(nameof(Team.GroupId))]
    public ICollection<Team> Teams { get; set; } = [];

    public virtual ICollection<TeamChildGroup> ChildGroups { get; set; } = [];

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;

    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => Name;

    public string ToDescription() => ModelDescription.Join(Name, Id.ToString());
}
