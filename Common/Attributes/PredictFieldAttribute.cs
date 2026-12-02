namespace Common.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class PredictFieldAttribute(string foreignKey) : Attribute
{
    public string ForeignKey { get; } = foreignKey;
}