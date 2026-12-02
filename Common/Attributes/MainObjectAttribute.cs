namespace Common.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class MainObjectAttribute(string navigationProperty) : Attribute
{
    public string NavigationProperty { get; } = navigationProperty;
    public bool AllowOutsideSnapshot { get; set; }
}