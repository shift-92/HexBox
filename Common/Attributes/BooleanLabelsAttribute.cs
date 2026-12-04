namespace Common.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class BooleanLabelsAttribute(string trueLabel, string falseLabel) : Attribute
{
    public string Format(bool value) => value ? trueLabel : falseLabel;
}
