using System.ComponentModel.DataAnnotations;

namespace Common.Attributes;

/// <summary>
/// Свойство не может быть пустым или состоять только из пробелов
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class NotEmptyAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        ErrorMessage = Errors.NOT_EMPTY_FIELD;

        if (value is string s && string.IsNullOrWhiteSpace(s)) return false;

        return true;
    }
}