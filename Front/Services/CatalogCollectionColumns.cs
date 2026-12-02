using Common.Interfaces.Models;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;
using System.Reflection;

namespace Front.Services;

internal static class CatalogCollectionColumns
{
    internal static IEnumerable<TChild> RelatedRows<TParent, TChild>(IServiceProvider services, Columns<TParent> columns,
        TParent parent, string collection, Func<TChild, Guid?> foreignKey)
        where TParent : class, IModel where TChild : class, IModel
    {
        if (columns.IsCatalog || columns.Data?.Context.Mode == TableMode.Live)
            return services.GetRequiredService<WebDataService>().RelatedRows<TChild>(typeof(TParent), collection, parent.Id);
        return columns.Data is { } snapshot
            ? snapshot.Rows(typeof(TChild)).OfType<TChild>().Where(row =>
                foreignKey(row) == parent.Id && !snapshot.GetRowState(new(row.GetObjectType(), row.Id)).IsDeleted)
            : [];
    }

    internal static ColumnBuilder<TParent, List<TChild>> AddRelatedChildren<TParent, TChild>(
        IServiceProvider services, Columns<TParent> columns, string collection, Func<TChild, string>? label = null, Func<List<TChild>, string>? format = null,
        ColumnReadRequirement[]? canRead = null, Func<List<TChild>, object?>? catalogSort = null)
        where TParent : class, IModel where TChild : class, IModel, new()
    {
        var link = typeof(TParent).GetProperty(collection)?.GetCustomAttribute<PredictFieldAttribute>()
            ?? throw new InvalidOperationException($"Для {typeof(TParent).Name}.{collection} не указан внешний ключ.");
        var key = typeof(TChild).GetProperty(link.ForeignKey)
            ?? throw new InvalidOperationException($"В {typeof(TChild).Name} отсутствует {link.ForeignKey}.");
        return columns.AddCollection(collection,
            parent => RelatedRows(services, columns, parent, collection, (TChild child) => (Guid?)key.GetValue(child)),
            link.ForeignKey, new TChild().GetTitle(), label, format, canRead, catalogSort);
    }
}
