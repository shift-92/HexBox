using Common.Interfaces.Models;

namespace Common.Models.Rule;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class RuleNetObjectSubnet : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = NET_OBJECT_SUBNET;

    public const string OBJECT_NAME = NET_OBJECT_SUBNET_NAME;
    public const string TITLE = "Подсети сетевых объектов";

    private const string OBJECT_ACCESS = NET_OBJECT_SUBNET_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Подсеть")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [MainObject(nameof(Subnet))]
    [Select(nameof(SubnetId))]
    public Guid SubnetId { get; set; }

    [Display(Name = "Сетевой объект")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [MainObject(nameof(Object))]
    [Select(nameof(ObjectId))]
    public Guid ObjectId { get; set; }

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

    public virtual Subnet Subnet { get; set; } = null!;
    public virtual RuleNetObject Object { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => Id.ToString();
    public string ToDescription() => ToString();
}