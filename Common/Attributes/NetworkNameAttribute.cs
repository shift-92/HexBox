using System.ComponentModel.DataAnnotations;

namespace Common.Attributes;

/// <summary>
/// Свойство сетевое имя
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class NetworkNameAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        ErrorMessage = Errors.NETWORK_NAME_FIELD;

        if (value is string s) return Regexes.IsNetworkName().IsMatch(s);

        return true;
    }
}