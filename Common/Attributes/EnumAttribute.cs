using System.ComponentModel.DataAnnotations;

namespace Common.Attributes;

/// <summary>
/// Значение в перечислении
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class EnumAttribute<T> : ValidationAttribute where T : Enum
{
    public override bool IsValid(object? value)
    {
        ErrorMessage = string.Format(Errors.ENUM_FIELD, value, typeof(T));

        if (value is int i)
        {
            var values = Enum.GetValues(typeof(T)).Cast<int>().ToArray();
            return values.Contains(i);
        }
        else return false;
    }
}