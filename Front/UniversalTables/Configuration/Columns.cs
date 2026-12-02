using Common.Interfaces.Models;
using Microsoft.AspNetCore.Components;
using System.Linq.Expressions;
using System.Reflection;
using Front.UniversalTables.Models;
using Front.UniversalTables.Drafts;
using Front.UniversalTables.Services;

namespace Front.UniversalTables.Configuration;

public interface ITableConfiguration<T> where T : class, IModel
{
    void Configure(Columns<T> columns);
}

public sealed class Columns<T> where T : class, IModel
{
    public bool IsCatalog { get; init; }
    internal ITableDataSource? Data { get; init; }
    private readonly List<TableColumn> _items = [];
    public IReadOnlyList<TableColumn> Items => _items;
    public List<TableMenuItem> ContextMenu { get; }=[];
    public ColumnBuilder<T,TValue> Add<TValue>(Expression<Func<T,TValue>> expression, string? id = null)
    {
        var path = PropertyPath(expression);
        return Register<TValue>(id ?? path, path, NullSafe(expression));
    }

    public ColumnBuilder<T,List<TItem>> AddCollection<TItem>(Expression<Func<T,List<TItem>>> property, string title,
        Func<List<TItem>, string>? format = null, ColumnReadRequirement[]? canRead = null, bool requireForeignKey = true,
        Func<TItem, string>? itemLabel = null, Func<List<TItem>, object?>? catalogSort = null,
        Func<TItem, Guid>? catalogFilterKey = null, Expression<Func<TItem, IModel?>>? catalogTarget = null, bool catalogFilterByLabel = false)
        where TItem : class, IModel
    {
        return Collection(PropertyPath(property), property.Compile(), title, format, canRead, requireForeignKey,
            itemLabel, catalogSort, catalogFilterKey, catalogTarget, catalogFilterByLabel);
    }

    public ColumnBuilder<T,List<TItem>> AddCollection<TItem>(Expression<Func<T,ICollection<TItem>>> property,
        string title, Func<TItem,string>? itemLabel = null, Func<List<TItem>,string>? format = null,
        ColumnReadRequirement[]? canRead = null, string? id = null, bool requireForeignKey = true, Func<TItem, Guid>? catalogFilterKey = null,
        Expression<Func<TItem, IModel?>>? catalogTarget = null, bool catalogFilterByLabel = false) where TItem : class, IModel =>
        Collection(PropertyPath(property), property.Compile(), title, format, canRead, requireForeignKey, itemLabel, catalogFilterKey: catalogFilterKey, catalogTarget: catalogTarget, catalogFilterByLabel: catalogFilterByLabel, id: id);

    public ColumnBuilder<T,List<TItem>> AddCollection<TItem>(string property, Func<T,IEnumerable<TItem>> items,
        string foreignKey, string title, Func<TItem,string>? itemLabel = null, Func<List<TItem>,string>? format = null,
        ColumnReadRequirement[]? canRead = null, Func<List<TItem>,object?>? catalogSort = null, Func<TItem, Guid>? catalogFilterKey = null) where TItem : class, IModel
    {
        var builder = Collection(property, items, title, format, canRead, itemLabel: itemLabel, catalogSort: catalogSort, catalogFilterKey: catalogFilterKey);
        builder.Definition.Collection = new(typeof(TItem), foreignKey);
        return builder;
    }

    private ColumnBuilder<T,List<TItem>> Collection<TItem>(string path, Func<T,IEnumerable<TItem>> get, string title,
        Func<List<TItem>, string>? format = null, ColumnReadRequirement[]? canRead = null, bool requireForeignKey = true,
        Func<TItem, string>? itemLabel = null, Func<List<TItem>, object?>? catalogSort = null,
        Func<TItem, Guid>? catalogFilterKey = null, Expression<Func<TItem, IModel?>>? catalogTarget = null, bool catalogFilterByLabel = false, string? id = null)
        where TItem : class, IModel
    {
        var target = IsCatalog ? catalogTarget?.Compile() : null;
        List<TItem> Items(T row)
        {
            var items = get(row);
            if (Data is null || Data.Context.Mode == TableMode.Ticket) return items as List<TItem> ?? items.ToList();
            var readable = items.Where(item => Data.CanReadCollectionItem(item));
            return target is null ? readable.ToList() : readable
                .Where(link => target(link) is { } entity && entity.Id != Guid.Empty && Data.CanReadCollectionItem(entity))
                .DistinctBy(link => target(link)!.Id).ToList();
        }
        var builder = Register<List<TItem>>(id ?? path, path, row => Items((T)row));
        builder.Title(title).Display(row => format is null ? $"{Items(row).Count} шт." : format(Items(row)));
        if (catalogSort is not null) builder.CatalogSort(row => catalogSort(Items(row)));
        if (IsCatalog && catalogFilterKey is not null) builder.Definition.CollectionFilterKey = item => catalogFilterKey((TItem)item);
        if (target is not null)
        {
            var navigation = typeof(TItem).GetProperty(PropertyPath(catalogTarget!)) ?? throw new ArgumentException("Expected a target navigation property.", nameof(catalogTarget));
            var key = typeof(TItem).GetProperties().Single(p => ColumnMetadata.StringArgument(p, nameof(Common.Attributes.MainObjectAttribute)) == navigation.Name);
            builder.Definition.CatalogTarget = new(navigation.PropertyType, key.Name, row => Items((T)row).Select(link => target(link)!));
            builder.Definition.CollectionFilterKey = item => target((TItem)item)!.Id;
        }
        builder.Definition.FormVisible = false;
        builder.Definition.CollectionPresentation = new(builder.Definition.DisplayText!,
            item => itemLabel?.Invoke((TItem)item) ?? (format is null ? item.Id.ToString() : format([(TItem)item])), canRead, requireForeignKey);
        if (IsCatalog && catalogFilterByLabel)
        {
            builder.Definition.CollectionFilterKey = builder.Definition.CollectionPresentation.ItemLabel;
            builder.Definition.CollectionKeyType = typeof(string);
        }
        return builder;
    }

    public ColumnBuilder<T,TValue> AddComputed<TValue>(string id, Func<T,TValue> read,
        bool showInTicket = false, params ColumnReadPath[] readPaths)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return Register<TValue>(id, null, row => read((T)row), showInTicket, readPaths);
    }

    private ColumnBuilder<T,TValue> Register<TValue>(string key, string? path, Func<object,object?> getter,
        bool showInTicket = false, params ColumnReadPath[] readPaths)
    {
        if (_items.Any(x => x.Id == key)) throw new ArgumentException("Дубликат столбца:" + key);
        var column = new TableColumn
        {
            Id = key, PropertyPath = path ?? string.Empty, ValueType = typeof(TValue), Title = path ?? key,
            IsComputed = path is null, ShowInTicket = showInTicket, ReadPaths = path is null ? readPaths : null,
            Order = _items.Count, Read = getter, FilterValue = getter,
            FilterType = typeof(TValue), SortValue = getter
        };
        _items.Add(column);
        return new(column, IsCatalog);
    }
    public static Func<object,object?> NullSafe<TValue>(Expression<Func<T,TValue>> expression)
    {
        var compiled = expression.Compile();
        return item => { try { return compiled((T)item); } catch (NullReferenceException) { return null; } };
    }
    private static string PropertyPath(LambdaExpression expression)
    {
        Expression? node = expression.Body;
        while (node is UnaryExpression unary && unary.NodeType is ExpressionType.Convert or ExpressionType.ConvertChecked) node = unary.Operand;
        var parts = new Stack<string>();
        while (node is MemberExpression member && member.Member is PropertyInfo)
        {
            parts.Push(member.Member.Name); node = member.Expression;
        }
        if (node != expression.Parameters[0] || parts.Count == 0) throw new ArgumentException("Expected a property path, not a computed column expression.");
        return string.Join('.', parts);
    }
}

public sealed class ColumnBuilder<T,TValue>(TableColumn column, bool isCatalog = false) where T : class, IModel
{
    public TableColumn Definition => column;
    public ColumnBuilder<T,TValue> Title(string title) { column.Title = title; return this; }
    public ColumnBuilder<T,TValue> Description(string description) { column.Description = description; return this; }
    public ColumnBuilder<T,TValue> CatalogReference<TTarget>(Func<T,TTarget?> read) where TTarget : class, IModel
    {
        return isCatalog ? Reference(read) : this;
    }
    public ColumnBuilder<T,TValue> Reference<TTarget>(Func<T,TTarget?> read) where TTarget : class, IModel
    {
        column.Reference = new(typeof(TTarget), column.PropertyPath, typeof(TValue) == typeof(Guid?))
            { ReadNavigation = row => read((T)row) };
        return this;
    }
    public ColumnBuilder<T,TValue> CatalogLabel(string field) { if (isCatalog) column.CatalogLabelField = field; return this; }
    public ColumnBuilder<T,TValue> CatalogLabel<TItem>(Func<TItem, Func<string, bool>, string?> format) where TItem : class, IModel
    {
        if (isCatalog) column.FormatCatalogLabel = (item, canRead) => format((TItem)item, canRead);
        return this;
    }
    public ColumnBuilder<T,TValue> Width(double width) { column.Width = width; return this; }
    public ColumnBuilder<T,TValue> CatalogLayout(int order, double width)
    {
        if (isCatalog) { column.Order = order; column.Width = width; }
        return this;
    }
    public ColumnBuilder<T,TValue> Editable(bool value = true, bool inCatalog = false, bool onCatalogCreate = false)
    {
        column.CellEditable = isCatalog ? inCatalog : value;
        column.EditableOnCatalogCreate = onCatalogCreate;
        return this;
    }
    public ColumnBuilder<T,TValue> ValuesChanged(Action<FieldChanges> rule) { column.ValuesChanged = rule; return this; }
    public ColumnBuilder<T,TValue> Disabled(Func<FormDraft,bool> rule) { column.Disabled = rule; return this; }
    public ColumnBuilder<T,TValue> Predict<TItem>(Func<FormDraft,TItem,bool> rule)
    {
        column.Predict = (draft, candidate) => candidate is TItem item && rule(draft, item);
        return this;
    }
    public ColumnBuilder<T,TValue> FilterValue<TFilter>(Expression<Func<T,TFilter>> expression)
    {
        column.FilterValue = Columns<T>.NullSafe(expression); column.FilterType = typeof(TFilter);
        column.FilterKind = FilterKind.Scalar; column.HasCustomFilter = true; return this;
    }
    public ColumnBuilder<T,TValue> SortValue<TSort>(Expression<Func<T,TSort>> expression) { column.SortValue = Columns<T>.NullSafe(expression); column.HasCustomSort = true; return this; }
    public ColumnBuilder<T,TValue> Display(Func<T,string> display)
    {
        column.Display = item => builder => builder.AddContent(0, display((T)item));
        column.DisplayText = item => display((T)item);
        column.CatalogText ??= column.DisplayText;
        return this;
    }
    public ColumnBuilder<T,TValue> CatalogDisplay(Func<T,string> display) { column.CatalogText = item => display((T)item); return this; }
    public ColumnBuilder<T,TValue> CatalogSort<TSort>(Func<T,TSort> sort) { column.CatalogSortValue = item => sort((T)item); return this; }
    public ColumnBuilder<T,TValue> SearchText(Func<T,string> text) { column.SearchText = item => text((T)item); return this; }
    public ColumnBuilder<T,TValue> Display(Func<T,RenderFragment> display) { column.Display = item => display((T)item); column.DisplayText = null; return this; }
    public ColumnBuilder<T,TValue> Tooltip(Func<T,RenderFragment> tooltip) { column.TooltipTemplate = context => tooltip((T)context.Row); return this; }
    public ColumnBuilder<T,TValue> FilterTemplate(RenderFragment<FilterChoiceContext> template) { column.FilterTemplate = template; return this; }
    public ColumnBuilder<T,TValue> FilterTemplate<TProperty>(RenderFragment<FilterChoiceContext> template, Expression<Func<T,TProperty>> property) { column.FilterTemplate = template; column.FilterChoiceValue = Columns<T>.NullSafe(property); return this; }
    public ColumnBuilder<T,TValue> DefaultFilterOperator(FilterOperator operation) { column.DefaultFilterOperator = operation; return this; }
}
