namespace Common.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class HistoryTypeAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}