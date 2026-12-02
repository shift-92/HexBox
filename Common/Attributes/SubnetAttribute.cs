using NetTools;
using System.ComponentModel.DataAnnotations;

namespace Common.Attributes;

/// <summary>
/// Свойство в формате подсети
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class SubnetAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        ErrorMessage = Errors.SUBNET_FIELD;

        if (value is string s) return IPAddressRange.TryParse(s, out _);

        return true;
    }
}