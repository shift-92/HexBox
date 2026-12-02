using Common.Attributes;
using Common.Interfaces.Models;
using System.Reflection;
using Front.UniversalTables.Models;

namespace Front.UniversalTables.Services;

public static class RowRelations
{
    // Перестраивайте навигационные свойства для строк, принадлежащих снимку (snapshot); никогда не изменяйте строки в общем кэше.
    public static void Rebuild(IReadOnlyDictionary<Type, IReadOnlyList<object>> rows, Func<object, bool>? includeChild = null)
    {
        var byId = rows.ToDictionary(pair => pair.Key, pair => pair.Value.ToDictionary(row => ((IModel)row).Id));
        foreach (var (type, instances) in rows)
        {
            if (instances.Count == 0) continue;
            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (ColumnMetadata.StringArgument(property, nameof(MainObjectAttribute)) is string navigationName)
                {
                    ValidateKey(property);
                    var navigation = type.GetProperty(navigationName);
                    if (navigation?.SetMethod is null || !typeof(IModel).IsAssignableFrom(navigation.PropertyType)) throw new InvalidOperationException($"Недопустимая навигация: {type.Name}.{navigationName}");

                    byId.TryGetValue(navigation.PropertyType, out var targets);
                    foreach (var row in instances)
                        navigation.SetValue(row, property.GetValue(row) is Guid id ? targets?.GetValueOrDefault(id) : null);
                }

                if (ColumnMetadata.StringArgument(property, nameof(PredictFieldAttribute)) is not string keyName) continue;
                var childType = CollectionRelations.ElementType(property.PropertyType)
                    ?? throw new InvalidOperationException($"Ожидалась коллекция объектов: {type.Name}.{property.Name}");
                var key = childType.GetProperty(keyName) ?? throw new InvalidOperationException($"Неизвестный внешний ключ: {childType.Name}.{keyName}");
                ValidateKey(key);
                var children = rows.GetValueOrDefault(childType) ?? Array.Empty<object>();
                var collectionMembers = includeChild is null ? children : children.Where(includeChild);
                var childrenByParent = collectionMembers.ToLookup(child => (Guid?)key.GetValue(child));
                var fill = typeof(RowRelations).GetMethod(nameof(Fill), BindingFlags.Static | BindingFlags.NonPublic)!
                    .MakeGenericMethod(childType).CreateDelegate<Action<object, IEnumerable<object>>>();
                foreach (var parent in instances)
                {
                    var collection = property.GetValue(parent) ?? throw new InvalidOperationException($"Коллекция не инициализирована: {type.Name}.{property.Name}");
                    fill(collection, childrenByParent[((IModel)parent).Id]);
                }
            }
        }
    }

    private static void Fill<T>(object target, IEnumerable<object> members)
    {
        var collection = (ICollection<T>)target;
        collection.Clear();
        foreach (var member in members) collection.Add((T)member);
    }

    private static void ValidateKey(PropertyInfo key)
    {
        if (key.PropertyType != typeof(Guid) && key.PropertyType != typeof(Guid?)) throw new InvalidOperationException($"FK должен быть Guid или Guid?: {key.DeclaringType?.Name}.{key.Name}");
    }
}