namespace Common.Attributes;

[AttributeUsage(AttributeTargets.Property)]
public sealed class HistoryDeleteBehaviorAttribute(ReferenceDeleteBehavior behavior) : Attribute
{
    public ReferenceDeleteBehavior Behavior { get; } = behavior;
}