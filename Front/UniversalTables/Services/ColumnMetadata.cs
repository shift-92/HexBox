using Common.Attributes;
using Common.Interfaces.Models;
using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;

namespace Front.UniversalTables.Services;

public static class ColumnMetadata
{
    private static PropertyInfo[] Resolve(Type root, string path)
    {
        var parts = new List<PropertyInfo>();
        foreach (var name in path.Split('.'))
        {
            var property = root.GetProperty(name, BindingFlags.Public | BindingFlags.Instance)
                ?? throw new InvalidOperationException($"Property {root.Name}.{name} not found.");
            parts.Add(property); root = property.PropertyType;
        }
        return parts.ToArray();
    }
    private static object? Read(object root, IEnumerable<PropertyInfo> properties)
    {
        object? value = root;
        foreach (var property in properties) { if (value is null) return null; value = property.GetValue(value); }
        return value;
    }
    internal static string? StringArgument(PropertyInfo property, string attributeName) => property.CustomAttributes
        .FirstOrDefault(a => a.AttributeType.Name == attributeName)?.ConstructorArguments
        .LastOrDefault(a => a.ArgumentType == typeof(string)).Value as string;

    public static void Apply(Type modelType, IReadOnlyList<TableColumn> columns, ITableDataSource? data = null)
    {
        var nullability = new NullabilityInfoContext();
        foreach (var column in columns)
        {
            if (column.IsComputed)
            {
                column.CellEditable = false;
                column.FormVisible = false;
                column.FormEditable = false;
                continue;
            }
            var path = Resolve(modelType, column.PropertyPath);
            var leaf = path[^1];
            column.BooleanLabels = leaf.GetCustomAttribute<BooleanLabelsAttribute>();
            column.NullableText = leaf.PropertyType == typeof(string) && nullability.Create(leaf).WriteState == NullabilityState.Nullable;
            var ownerType = path.Length == 1 ? modelType : path[^2].PropertyType;
            var oneToOne = path.Length > 1 && path.Take(path.Length - 1).All(p => p.CustomAttributes.Any(a => a.AttributeType.Name == nameof(OneToOneAttribute)));
            column.OneToOne = oneToOne;
            if (path.Length > 1 && !oneToOne) { column.CellEditable = false; column.FormEditable = false; }
            if (column.PropertyPath == nameof(IModel.Id)) { column.CellEditable = false; column.FormEditable = false; }
            var type = leaf.PropertyType;
            if (CollectionRelations.ElementType(type) is Type declaredElement)
            {
                var element = column.Collection?.ElementType ?? declaredElement;
                var fk = column.Collection?.ForeignKey ?? StringArgument(leaf, nameof(PredictFieldAttribute))
                    ?? throw new InvalidOperationException("Missing PredictField: " + column.PropertyPath);
                var fkProperty = element.GetProperty(fk);
                if (fkProperty is null || (fkProperty.PropertyType != typeof(Guid) && fkProperty.PropertyType != typeof(Guid?)))
                    throw new InvalidOperationException("Invalid collection FK: " + fk);
                column.Collection = new(element, fk);
                if (!column.HasCustomFilter) column.FilterKind = FilterKind.CollectionElements;
                if (!column.HasCustomSort) column.SortValue = row => (column.Read(row) as IEnumerable)?.Cast<object>().Count() ?? 0;
                continue;
            }
            PropertyInfo? foreignKey = null;
            PropertyInfo? navigation = null;
            foreach (var candidate in ownerType.GetProperties())
            {
                var navigationName = StringArgument(candidate, nameof(MainObjectAttribute));
                if (navigationName is null || (candidate.Name != leaf.Name && navigationName != leaf.Name)) continue;
                if (foreignKey is not null) throw new InvalidOperationException("Ambiguous navigation: " + column.PropertyPath);
                foreignKey = candidate; navigation = ownerType.GetProperty(navigationName);
            }
            var property = foreignKey ?? leaf;
            column.Validators = property.GetCustomAttributes<ValidationAttribute>().ToArray();
            var nonNullable = nullability.Create(property).WriteState == NullabilityState.NotNull;
            column.Required |= foreignKey?.PropertyType == typeof(Guid) || column.Validators.Any(rule =>
                rule is RequiredAttribute || nonNullable && (rule is NotDefaultAttribute ||
                    property.PropertyType == typeof(string) && !rule.RequiresValidationContext && !rule.IsValid(string.Empty)));
            if (column.Validators.Any(rule => rule is IpAddressAttribute)) column.NetworkMask = "ipv4";
            if (column.Validators.Any(rule => rule is SubnetAttribute)) column.NetworkMask = "subnet";
            if (foreignKey is null) continue;
            if (navigation is null || !typeof(IModel).IsAssignableFrom(navigation.PropertyType)) throw new InvalidOperationException("Invalid navigation: " + column.PropertyPath);
            if (foreignKey.PropertyType != typeof(Guid) && foreignKey.PropertyType != typeof(Guid?)) throw new InvalidOperationException("FK must be Guid or Guid?.");
            var prefix = path.Take(path.Length - 1).ToArray();
            var fkPath = string.Join('.', prefix.Select(p => p.Name).Append(foreignKey.Name));
            var targetType = column.Reference?.TargetType ?? navigation.PropertyType;
            var readCatalogNavigation = column.Reference?.ReadNavigation;
            var catalog = data?.Context.IsCatalog == true ? data : null;
            object? Target(object row)
            {
                if (readCatalogNavigation is not null) return readCatalogNavigation(row);
                var owner = Read(row, prefix);
                return owner is null ? null : navigation.GetValue(owner);
            }
            bool Hidden(object? target) => catalog is not null && target is IModel item && !catalog.CanReadCollectionItem(item);
            object? ReadNavigation(object row)
            {
                var target = Target(row);
                return Hidden(target) ? null : target;
            }
            column.Reference = new(targetType, fkPath, foreignKey.PropertyType == typeof(Guid?))
            {
                ReadNavigation = ReadNavigation,
                ExternalToTicket = foreignKey.IsDefined(typeof(ExternalReferenceAttribute))
            };
            if ((column.CatalogLabelField is not null || column.FormatCatalogLabel is not null) && data is not null)
            {
                var labelPath = column.CatalogLabelField is { } field ? Resolve(targetType, field) : [];
                var canRead = labelPath.All(property =>
                {
                    var type = property.DeclaringType!;
                    var fk = type.GetProperties().FirstOrDefault(p => StringArgument(p, nameof(MainObjectAttribute)) == property.Name);
                    return data.CanReadField(type, fk?.Name ?? property.Name);
                });
                string? Label(IModel item)
                {
                    if (column.FormatCatalogLabel is { } format)
                    {
                        if (!data.CanReadReferenceType(targetType) || !data.CanReadCollectionItem(item)) return null;
                        var label = format(item, name => data.CanReadField(targetType, name));
                        return string.IsNullOrWhiteSpace(label) ? item.Id.ToString() : label;
                    }
                    if (!canRead) return null;
                    object? value = item;
                    foreach (var property in labelPath)
                    {
                        if (value is not IModel model || !data.CanReadCollectionItem(model)) return null;
                        value = property.GetValue(model);
                    }
                    return value?.ToString();
                }
                column.Reference = column.Reference with { CatalogLabel = Label };
                column.CatalogText = row => ReadNavigation(row) is IModel item ? Label(item) ?? string.Empty : string.Empty;
                column.CatalogSortValue = column.CatalogText;
            }
            if (!column.HasCustomFilter)
            {
                var keyPath = prefix.Append(foreignKey).ToArray();
                column.FilterKind = FilterKind.Reference;
                column.FilterType = foreignKey.PropertyType;
                column.FilterValue = row => catalog is not null && Hidden(Target(row)) ? null : Read(row, keyPath);
            }
            if (!column.HasCustomSort)
            {
                column.SortValue = row => ReadNavigation(row)?.ToString();
            }
        }
    }

    public static void ApplyLayout(IReadOnlyList<TableColumn> columns, LayoutSettings settings)
    {
        void Apply(IEnumerable<ColumnLayout> source, bool global)
        {
            foreach (var value in source)
            {
                var column = columns.FirstOrDefault(c => c.Id == value.ColumnId);
                if (column is null) continue;
                if (value.Order is int order) column.Order = order;
                if (value.Width is double width && double.IsFinite(width)) column.Width = Math.Max(column.MinWidth, width);
                if (value.Visible is bool visible) column.Visible = visible;
                if (global && value.Title is not null) column.Title = value.Title;
            }
        }
        Apply(settings.Global, true); Apply(settings.User, false);
        foreach (var column in columns)
        {
            if (!double.IsFinite(column.Width) || !double.IsFinite(column.MinWidth) || column.MinWidth < 24)
                throw new InvalidOperationException("Invalid column width: " + column.Id);
            column.Width = Math.Max(column.MinWidth, column.Width);
        }
    }
}
