using Common.Interfaces.Models;

namespace Common.Models.Vm;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class VmOwner : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = VM_OWNER;

    public const string OBJECT_NAME = VM_OWNER_NAME;
    public const string TITLE = "Владельцы виртуальной машины";

    private const string OBJECT_ACCESS = VM_OWNER_ACCESS;

    [Select(nameof(Id))]
    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    public Guid Id { get; set; }

    [Select(nameof(VmId))]
    [MainObject(nameof(Vm))]
    [Display(Name = "ВМ")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read)]
    [NotDefault]
    public Guid VmId { get; set; }

    [Select(nameof(UserId))]
    [MainObject(nameof(User))]
    [Display(Name = "Пользователь")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    [NotDefault]
    public Guid UserId { get; set; }

    [Select(nameof(UserBy))]
    [Display(Name = "Автор")]
    [Access(OBJECT_ACCESS + "101" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public Guid UserBy { get; set; }

    [Select(nameof(ServiceBy))]
    [Display(Name = "Сервис")]
    [Access(OBJECT_ACCESS + "102" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public Guid? ServiceBy { get; set; }

    [Select(nameof(SequenceId))]
    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    public long SequenceId { get; set; }

    public virtual Vm Vm { get; set; } = null!;

    public virtual User.User User { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;

    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;

    public override string ToString() => Id.ToString();

    public string ToDescription() => ToString();
}