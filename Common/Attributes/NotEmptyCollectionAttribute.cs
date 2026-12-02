using System.ComponentModel.DataAnnotations;

namespace Common.Attributes;

/// <summary>
/// Коллекция не может быть пустой
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public class NotEmptyCollectionAttribute<T> : ValidationAttribute where T : class
{
    public override bool IsValid(object? value)
    {
        ErrorMessage = Errors.NOT_EMPTY_COLLECTION;

        if (value == null) return false;
        if (value is ICollection<T> c) return c.Count > 0;

        return true;
    }
}