using System.ComponentModel.DataAnnotations.Schema;
using Common.Interfaces.Models;
using Front.UniversalTables.Services;
using System.Reflection;

namespace Front.Services;

internal sealed class CatalogRelations
{
    private readonly Dictionary<(Type Parent, string Collection), Relation> _collections = [];
    private readonly ILookup<Type, Relation> _byType;

    internal CatalogRelations(IReadOnlyDictionary<string, CatalogCache> caches)
    {
        foreach (var parent in caches.Values)
        {
            foreach (var collection in parent.Type.GetProperties())
            {
                var link = collection.GetCustomAttribute<PredictFieldAttribute>();
                var inverse = collection.GetCustomAttribute<InversePropertyAttribute>();
                if (link is null && inverse is null) continue;
                var declaredChild = inverse is null ? CollectionRelations.ElementType(collection.PropertyType) : collection.PropertyType;
                if (declaredChild is null || !Common.Models.Data.DataNameTypes.TryGetValue(declaredChild, out var childName))
                    throw new InvalidOperationException($"Неизвестный тип коллекции {parent.Name}.{collection.Name}.");
                if (!caches.TryGetValue(childName, out var child)) continue;
                var key = link is not null ? child.Type.GetProperty(link.ForeignKey) : child.Type.GetProperties()
                    .SingleOrDefault(property => property.GetCustomAttribute<MainObjectAttribute>()?.NavigationProperty == inverse!.Property);
                var navigation = key?.GetCustomAttribute<MainObjectAttribute>() is { } main
                    ? child.Type.GetProperty(main.NavigationProperty) : null;
                if (key is null || (key.PropertyType != typeof(Guid) && key.PropertyType != typeof(Guid?)) ||
                    navigation?.SetMethod is null || navigation.PropertyType != parent.Type)
                    throw new InvalidOperationException($"Некорректная связь {parent.Name}.{collection.Name} через {child.Name}.{key?.Name ?? inverse?.Property ?? link?.ForeignKey}.");
                var relationType = typeof(Relation<>).MakeGenericType(child.Type);
                _collections.Add((parent.Type, collection.Name),
                    (Relation)Activator.CreateInstance(relationType, parent, child, key, navigation, collection)!);
            }
        }
        _byType = _collections.Values.SelectMany(link => new[] { link.Parent, link.Child }.Distinct()
            .Select(cache => (cache.Type, Link: link))).ToLookup(pair => pair.Type, pair => pair.Link);

        foreach (var cache in caches.Values)
        {
            // События дочерних каталогов обновляют также счётчики и подписи всех связанных справочников.
            var observed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var visited = new HashSet<CatalogCache>();
            var pending = new Stack<CatalogCache>();
            pending.Push(cache);
            while (pending.TryPop(out var next))
            {
                if (!visited.Add(next)) continue;
                observed.UnionWith(next.EventTypes);
                foreach (var link in _byType[next.Type]) pending.Push(next == link.Parent ? link.Child : link.Parent);
            }
            cache.EventTypes = [.. observed];
        }
    }

    internal void Refresh(Type type)
    {
        foreach (var link in _byType[type]) link.Refresh(type);
    }

    internal IModel? Parent(Type parent, string collection, Guid id) =>
        _collections[(parent, collection)].FindParent(id);

    internal IEnumerable<T> Children<T>(Type parent, string collection, Guid id) where T : class, IModel =>
        ((Relation<T>)_collections[(parent, collection)]).Children(id);

    private abstract class Relation(CatalogCache parent, CatalogCache child)
    {
        internal CatalogCache Parent { get; } = parent;
        internal CatalogCache Child { get; } = child;
        protected volatile Dictionary<Guid, IModel> Parents = [];
        internal IModel? FindParent(Guid id) => Parents.GetValueOrDefault(id);
        internal abstract void Refresh(Type type);
    }

    private sealed class Relation<T>(CatalogCache parent, CatalogCache child, PropertyInfo key, PropertyInfo navigation, PropertyInfo collection)
        : Relation(parent, child) where T : class, IModel
    {
        private readonly bool _canStoreSingle = collection.PropertyType == typeof(T);
        private readonly bool _canStoreChildren = collection.PropertyType.IsAssignableFrom(typeof(List<T>));
        private volatile ILookup<Guid?, T> _children = Enumerable.Empty<T>().ToLookup(row => (Guid?)key.GetValue(row));

        internal IEnumerable<T> Children(Guid id) => _children[id];

        internal override void Refresh(Type type)
        {
            if (type == Parent.Type)
            {
                var parents = Parent.Rows.ToDictionary(row => row.Id);
                if (_canStoreChildren || _canStoreSingle)
                    foreach (var (id, previous) in Parents)
                        if (!ReferenceEquals(previous, parents.GetValueOrDefault(id))) collection.SetValue(previous, _canStoreSingle ? null : new List<T>());
                Parents = parents;
            }
            var children = _children;
            if (type == Child.Type)
            {
                var rows = Child.Rows.Cast<T>();
                foreach (var removed in _children.SelectMany(group => group).Except<T>(rows, ReferenceEqualityComparer.Instance))
                    navigation.SetValue(removed, null);
                children = rows.ToLookup(row => (Guid?)key.GetValue(row));
            }
            foreach (var group in children)
            {
                var owner = group.Key is Guid id ? FindParent(id) : null;
                foreach (var row in group)
                    if (!ReferenceEquals(navigation.GetValue(row), owner)) navigation.SetValue(row, owner);
            }
            if (_canStoreChildren)
            {
                foreach (var (id, owner) in Parents)
                {
                    var members = children[id];
                    if (collection.GetValue(owner) is IEnumerable<T> previous && previous.SequenceEqual(members, ReferenceEqualityComparer.Instance)) continue;
                    collection.SetValue(owner, members.ToList());
                }
            }
            if (_canStoreSingle)
                foreach (var (id, owner) in Parents)
                {
                    var current = children[id].FirstOrDefault();
                    if (!ReferenceEquals(collection.GetValue(owner), current)) collection.SetValue(owner, current);
                }
            _children = children;
        }
    }
}
