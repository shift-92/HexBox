using Common.Interfaces.Models;

namespace Common.Models.Team;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class TeamChildGroup : IModel, ISequence
{
    public const string OBJECT_TYPE = "TeamChildGroup";

    public const string OBJECT_NAME = "Дочерние группа команды";

    private const string OBJECT_ACCESS = "";

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    public Guid Id { get; set; }

    [Display(Name = "Ключ группы")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    public Guid Key { get; set; }

    [Display(Name = "Родительская группа")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    public Guid GroupId { get; set; }

    [Display(Name = "Дата изменения")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    public DateTime UpdatedUtc { get; set; }

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public long SequenceId { get; set; }

    public virtual TeamGroup Group { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;

    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => ModelDescription.Join(ModelDescription.NameOrId(Group?.Name, GroupId), Key.ToString());

    public string ToDescription() => ToString();
}
