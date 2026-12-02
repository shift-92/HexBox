using System.ComponentModel.DataAnnotations;

namespace Common.Attributes;

/// <summary>
/// Свойство не может быть по умолчанию
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class NotDefaultAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        ErrorMessage = Errors.NOT_DEFAULT_FIELD;

        if (value is int i) return i != default;
        if (value is long l) return l != default;
        if (value is Guid g) return g != default;

        return true;
    }
}