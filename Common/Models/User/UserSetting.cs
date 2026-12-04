using Common.Interfaces.Models;

namespace Common.Models.User;

public class UserSetting : IModel, ISequence
{
    public const string OBJECT_TYPE = "UserSetting";

    public const string OBJECT_NAME = "Настройки пользователя";

    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public long SequenceId { get; set; }

    public virtual User User { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => ModelDescription.Join(ModelDescription.NameOrId(User?.Login, UserId), Type);
    public string ToDescription() => ToString();
}
