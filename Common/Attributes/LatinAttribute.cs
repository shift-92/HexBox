using System.ComponentModel.DataAnnotations;

namespace Common.Attributes;

/// <summary>
/// Свойство может состоять только из латинских букв
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class LatinAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        ErrorMessage = Errors.LATIN_FIELD;

        if (value is string s) return Regexes.IsLatin().IsMatch(s);

        return true;
    }
}