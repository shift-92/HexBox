using Common.Interfaces.Models;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Drafts;
using Microsoft.AspNetCore.Components;

namespace Front.Components.Shared;

public partial class CatalogTable<TModel> where TModel : class, IModel
{
    [Inject] private TableOptions Options { get; set; } = default!;

    private sealed record PropertyCard(Guid ParentId, TableColumn? Source, IModel Item, IReadOnlyList<TableColumn> Columns);
    private readonly Dictionary<Type, IReadOnlyList<TableColumn>> _propertyColumns = [];
    private PropertyCard? _card;

    private PropertyCard? ResolveCard(Guid parentId, TableColumn? source, bool refreshColumns = false)
    {
        if (_data.FindReadableItem(typeof(TModel), parentId) is not TModel row) return null;
        IModel item = row;
        var type = typeof(TModel);
        if (source is not null)
        {
            if (source.Reference is not { } link || !Registry.Contains(link.TargetType) || !_data.CanReadField(typeof(TModel), link.ForeignKeyPath) ||
                FormDraft.ReadPath(row, link.ForeignKeyPath) is not Guid id || id == Guid.Empty ||
                _data.FindReadableItem(link.TargetType, id) is not { } target) return null;
            item = target;
            type = link.TargetType;
        }

        if (refreshColumns || !_propertyColumns.TryGetValue(type, out var columns))
        {
            columns = Registry.Get(type).CreateColumns(Services, _data);
            _propertyColumns[type] = columns;
        }
        return columns.Count == 0 ? null : new(parentId, source, item, columns);
    }

    private TableMenuItem PropertyItem(string id, string title, TableMenuArea area, int order)
    {
        PropertyCard? Card(TableMenuContext context, bool refreshColumns = false)
        {
            if (!ReferenceEquals(context.Data, _data) || context.Row is not TModel row ||
                (area == TableMenuArea.Cell && context.Column?.Reference is null)) return null;
            return ResolveCard(row.Id, area == TableMenuArea.Cell ? context.Column : null, refreshColumns);
        }
        return new()
        {
            Id = id, Title = title, Areas = area, Order = order,
            Visible = context => Card(context) is not null,
            Execute = context =>
            {
                if (_workspace.Windows.Count == 0 && Card(context, refreshColumns: true) is { } card)
                {
                    _card = card;
                    var type = card.Source?.Reference?.TargetType ?? typeof(TModel);
                    var model = Registry.Get(type);
                    _workspace.OpenProperties(new(model.ObjectType, card.Item.Id), $"{title} — {model.Title}");
                }
                return Task.CompletedTask;
            }
        };
    }

    private string PropertyText(IModel item, TableColumn column)
    {
        if (column.CollectionPresentation is { } presentation) return presentation.Text(item);
        if (column.Collection is { } collection && column.Read(item) is IEnumerable<IModel> children)
            return $"{_data.CountReadableItems(collection.ElementType, children)} шт.";
        if (column.CatalogText is { } text) return text(item);
        if (column.Reference is { } link)
        {
            var key = FormDraft.ReadPath(item, link.ForeignKeyPath);
            return key is Guid id && link.ReadNavigation?.Invoke(item) is IModel target && target.Id == id
                ? target.ToString() ?? "" : Options.Format(key);
        }
        return Options.Format(column.Read(item), column);
    }
}
