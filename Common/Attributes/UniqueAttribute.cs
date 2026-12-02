namespace Common.Attributes;

/// <summary>
/// Свойство должно быть уникальным
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class UniqueAttribute : Attribute
{
}