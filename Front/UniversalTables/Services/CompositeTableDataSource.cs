using Common.Interfaces.Models;
using Front.UniversalTables.Models;
namespace Front.UniversalTables.Services;

// Application supplies already-materialized session objects. This adapter never mutates cache objects.
public sealed class CompositeTableDataSource : ITableDataSource
{
    private readonly TableModelRegistry _registry;
    private readonly Func<Type,IReadOnlyList<object>> _cache;
    private readonly Func<Type,IReadOnlyList<object>> _session;
    private readonly Func<Type,bool> _tracked;
    private readonly Func<Type,IReadOnlySet<Guid>> _deleted;
    private readonly Func<TableKey,RowState> _state;
    private readonly Func<CellKey,CellDifference> _difference;
    private readonly Func<TableKey,bool> _canEdit;
    private readonly Func<TableKey,object?>? _originalRow;
    private readonly Func<Type,string,bool>? _canReadField;
    internal Func<Type, IReadOnlyList<object>>? ReferenceRows { private get; init; }
    private readonly Dictionary<Type, Dictionary<Guid, IModel>> _liveReferenceRows = [];
    internal Func<IModel, ReferenceOption?> CachedReference { private get; init; } = ReferenceOption.FromModel;
    internal Func<IModel, ReferenceOption> SessionReference { private get; init; } = ReferenceOption.FromModel;
    internal Func<Type, IReadOnlyDictionary<Guid, ReferenceOption>?>? AdditionalReferences { private get; init; }
    internal Func<TableKey, bool> IsActiveTicketRow { get; init; } = _ => false;
    internal ReferenceOption? AdditionalReference(Type type, Guid id) => AdditionalReferences?.Invoke(type)?.GetValueOrDefault(id);
    public Func<IModel,bool>? CollectionItemAccess { private get; init; }
    public Func<Type,string,bool>? CollectionFieldAccess { private get; init; }
    public bool CanReadCollectionField(Type type, string field) => CollectionFieldAccess?.Invoke(type, field) ?? CanReadField(type, field);
    public bool CanReadCollectionItem(IModel item) => CollectionItemAccess?.Invoke(item) ?? true;
    public bool CanReadField(Type type, string property) => _canReadField?.Invoke(type, property) ?? true;
    internal Func<string, string, bool>? RequiredField { private get; init; }
    internal Func<CellKey, bool>? MissingField { private get; init; }
    public bool IsRequiredField(string objectType, string field) => RequiredField?.Invoke(objectType, field) == true;
    public bool IsMissingField(CellKey key) => MissingField?.Invoke(key) == true;
    public TableContext Context {get;}
    public TableEventLog? EventLog { get; init; }
    public event Action<DataInvalidation>? Invalidated;
    public CompositeTableDataSource(TableContext context,TableModelRegistry registry,
        Func<Type,IReadOnlyList<object>> cache,Func<Type,IReadOnlyList<object>> session,
        Func<Type,bool> tracked,Func<Type,IReadOnlySet<Guid>> deleted,
        Func<TableKey,RowState> state,Func<CellKey,CellDifference> difference,Func<TableKey,bool> canEdit,
        Func<TableKey,object?>? originalRow=null, Func<Type,string,bool>? canReadField=null)
    {
        Context=context; _registry=registry; _cache=cache; _session=session; _tracked=tracked;
        _deleted=deleted; _state=state; _difference=difference; _canEdit=canEdit;
        _originalRow=originalRow;
        _canReadField=canReadField;
    }
    public IReadOnlyList<object> Rows(Type registeredType)
    {
        _registry.Get(registeredType);
        return Context.Mode==TableMode.Ticket && _tracked(registeredType) ? _session(registeredType) : _cache(registeredType);
    }
    public IReadOnlyList<ReferenceOption> ReferenceOptions(Type registeredType)
    {
        _registry.Get(registeredType);
        var result = new Dictionary<Guid, ReferenceOption>();
        foreach (var item in (ReferenceRows ?? _cache)(registeredType).Cast<IModel>())
            if (CachedReference(item) is { } option) result[item.Id] = option;
        if(Context.Mode==TableMode.Ticket && _tracked(registeredType))
        {
            foreach (var item in _session(registeredType).Cast<IModel>()) result[item.Id] = SessionReference(item);
            foreach(var id in _deleted(registeredType)) result.Remove(id);
        }
        if (AdditionalReferences?.Invoke(registeredType) is { } extra)
            foreach (var option in extra.Values.Where(option => option.Selectable)) result.Add(option.Id, option);
        return [.. result.Values];
    }
    public ReferenceOption? ResolveReference(Type type,Guid id)
    {
        _registry.Get(type);
        if (AdditionalReference(type, id) is { } extra) return extra;
        object? item=null;
        var deleted=false;
        if(Context.Mode==TableMode.Ticket && _tracked(type))
        {
            deleted=_deleted(type).Contains(id);
            item=_session(type).FirstOrDefault(x=>((IModel)x).Id==id);
            if (deleted)
            {
                var option = item is IModel model ? SessionReference(model) : null;
                var label = option?.Label ?? id.ToString();
                return new(id, label + " (удалено)", false) { Description = (option?.Description ?? label) + " (удалено)" };
            }
        }
        if (item is IModel trackedRow) return SessionReference(trackedRow);
        var cachedRow = FindCachedRow(type, id);
        return cachedRow is null ? null : CachedReference(cachedRow);
    }
    private IModel? FindCachedRow(Type type, Guid id)
    {
        var source = ReferenceRows ?? _cache;
        if (Context.Mode != TableMode.Live) return source(type).Cast<IModel>().FirstOrDefault(row => row.Id == id);
        if (!_liveReferenceRows.TryGetValue(type, out var index))
        {
            index = [];
            foreach (var row in source(type).Cast<IModel>()) index.TryAdd(row.Id, row);
            _liveReferenceRows.Add(type, index);
        }
        return index.GetValueOrDefault(id);
    }
    public RowState GetRowState(TableKey key)=>Context.Mode==TableMode.Ticket ? _state(key) : new(false,false);
    public CellDifference GetDifference(CellKey key)=>Context.Mode==TableMode.Ticket ? _difference(key) : CellDifference.None;
    public object? GetOriginalRow(TableKey key)=>Context.Mode==TableMode.Ticket ? _originalRow?.Invoke(key) : null;
    public bool CanEdit(TableKey key)
    {
        if(Context.Mode==TableMode.Ticket)
        {
            var type=_registry.Get(key.ObjectType).Type;
            if(!_tracked(type) || _deleted(type).Contains(key.Id) || !_session(type).Any(x=>((IModel)x).Id==key.Id)) return false;
        }
        return _canEdit(key);
    }
    public bool CanRestore(TableKey key)
    {
        var type=_registry.Get(key.ObjectType).Type;
        return Context.Mode==TableMode.Ticket && _tracked(type) && _deleted(type).Contains(key.Id) && _canEdit(key);
    }
    public void PublishInvalidation(DataInvalidation change)
    {
        _liveReferenceRows.Clear();
        Invalidated?.Invoke(change);
    }
}
