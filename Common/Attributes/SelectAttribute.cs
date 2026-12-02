namespace Common.Attributes;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class SelectAttribute(string value) : Attribute
{
    public string Value { get; } = value;
}