using System.ComponentModel.DataAnnotations;

namespace Common.Attributes;

/// <summary>
/// Свойство в формате IPv4
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class IpAddressAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        ErrorMessage = Errors.IPV4_FIELD;

        if (value is string s) return Regexes.IPv4().IsMatch(s) && s.Split('.').FirstOrDefault(x => int.Parse(x) > 255) == null;

        return true;
    }
}