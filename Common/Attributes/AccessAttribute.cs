namespace Common.Attributes;

/// <summary>
/// Доступ к свойству для редактирования
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class AccessAttribute(string access, EnumLevelAccess levels) : Attribute
{
    public string Access { get; } = access;
    public EnumLevelAccess Levels { get; } = levels;
}