using Common.Interfaces.Models;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;

namespace Front.UniversalTables.Services;

public sealed record CatalogParentage(string Label, params string[] Parents)
{
    public string? ConfirmationMessage { get; init; }
    public IReadOnlySet<Guid>? ProtectedKeys { get; init; }
    public bool MutuallyExclusive { get; init; }
}

public sealed record CatalogReplacement(string Field, params string[] Parents);

public sealed class ModelRegistration(Type type, string objectType, string title, Func<IServiceProvider,bool,ITableDataSource?,IReadOnlyList<TableColumn>> configure)
{
    public ModelRegistration(Type type, string objectType, string title, Func<IServiceProvider,bool,IReadOnlyList<TableColumn>> configure)
        : this(type, objectType, title, (services, catalog, _) => configure(services, catalog)) { }
    public ModelRegistration(Type type, string objectType, string title, Func<IServiceProvider,IReadOnlyList<TableColumn>> configure)
        : this(type, objectType, title, (services, _) => configure(services)) { }

    public Type Type { get; } = type;
    public bool CatalogDefault { get; init; }
    public bool CatalogBulkEdit { get; init; }
    public bool CatalogHistoryRestore { get; init; }
    public bool EditCatalogFieldSettings { get; init; }
    public bool CatalogCreate { get; init; }
    public IReadOnlyList<Guid>? CatalogCreationKeys { get; init; }
    internal Guid? AvailableCreationKey(IEnumerable<object> rows) =>
        CatalogCreationKeys?.Except(rows.OfType<IModel>().Select(row => row.Id)).FirstOrDefault();
    public IReadOnlyList<string> CatalogAssignmentFields { get; init; } = [];
    public CatalogReplacement? CatalogReplacement { get; init; }
    public CatalogParentage? CatalogDelete { get; init; }
    public string ObjectType { get; } = objectType;
    public string Title { get; } = title;
    public IReadOnlyList<TableColumn> CreateColumns(IServiceProvider services) => configure(services, false, null);
    internal IReadOnlyList<TableColumn> CatalogEditColumns(IServiceProvider services, bool creating) =>
        configure(services, true, null).Where(column => column.CanEditInCatalog(creating)).ToArray();
    internal bool CanReadColumn(TableColumn column, ITableDataSource data)
    {
        if (column.IsComputed && !(data.Context.Mode == TableMode.Ticket ? column.ShowInTicket : data.Context.IsCatalog || column.ShowInLivePassport)) return false;
        if (!column.IsComputed && column.Collection is null) return data.CanReadField(Type, column.SettingsField);
        var paths = ReadPaths(column);
        return paths.Length == 0 || paths.Any(path => path.Allows(data));
    }

    internal ColumnReadPath[] ReadPaths(TableColumn column)
    {
        if (column.ReadPaths is { } paths) return paths;
        if (column.IsComputed) return [];
        if (column.Collection is not { } relation)
            return [new(null, ColumnReadRequirement.Field(Type, column.SettingsField))];

        List<ColumnReadRequirement> requirements = [ColumnReadRequirement.Collection(relation)];
        if (column.CatalogTarget is { } target)
        {
            requirements.Add(ColumnReadRequirement.CollectionField(relation.ElementType, target.ForeignKey));
            requirements.Add(ColumnReadRequirement.Model(target.Type));
        }
        if (column.CollectionPresentation is { } presentation)
        {
            if (presentation.RequireForeignKey) requirements.Add(ColumnReadRequirement.CollectionField(relation.ElementType, relation.ForeignKey));
            if (presentation.Requirements is { } extra) requirements.AddRange(extra);
        }
        return column.ReadPaths = [new(null, [.. requirements])];
    }
    public IReadOnlyList<TableColumn> CreateColumns(IServiceProvider services, ITableDataSource data)
    {
        var configured = configure(services, data.Context.IsCatalog, data);
        var columns = configured.Where(column => CanReadColumn(column, data)).ToArray();
        if (data.Context.IsCatalog)
            foreach (var column in columns)
            {
                var writable = column.CanEditInCatalog(data.IsCatalogCreation) && data.CanWriteField(Type, column.SettingsField);
                column.CanClearRelatedReference = writable && column.Reference is { Nullable: true };
                column.CellEditable = writable &&
                    (column.Reference is not { } reference || data.CanReadReferenceType(reference.TargetType));
                column.FormEditable = column.CellEditable && column.FormEditable != false;
                if (column.CatalogSortValue is { } sort) column.SortValue = sort;
            }
        return columns;
    }
    public Func<IServiceProvider,IReadOnlyList<TableMenuItem>>? ConfigureMenu { get; init; }
}

public sealed class TableModelRegistry
{
    internal Action<Type, TableColumn, ITableDataSource>? ConfigurePresentation { get; set; }
    public GlobalFilterOperators FilterOperators { get; } = new();
    private readonly Dictionary<Type,ModelRegistration> _byType = [];
    private readonly Dictionary<string,ModelRegistration> _byName = new(StringComparer.OrdinalIgnoreCase);
    public void Add<T>(string objectType, string title, Action<IServiceProvider,Columns<T>> configure, bool catalogCreate = false,
        CatalogParentage? catalogDelete = null, bool catalogBulkEdit = false, bool catalogHistoryRestore = false,
        bool editCatalogFieldSettings = false, double? catalogMinWidth = null, bool catalogDefault = false,
        string[]? catalogAssignmentFields = null, CatalogReplacement? catalogReplacement = null, bool isProjection = false,
        IReadOnlyList<Guid>? catalogCreationKeys = null) where T : class, IModel
    {
        if (_byType.ContainsKey(typeof(T)) || (!isProjection && _byName.ContainsKey(objectType))) throw new ArgumentException("Duplicate model registration.");
        if (isProjection && !_byName.ContainsKey(objectType)) throw new ArgumentException("Register the source model before its projection: " + objectType);
        var registration = new ModelRegistration(typeof(T), objectType, title, (services, isCatalog, data) =>
        {
            var columns = new Columns<T> { IsCatalog = isCatalog, Data = data }; configure(services, columns);
            ColumnMetadata.Apply(typeof(T), columns.Items, data);
            foreach (var column in columns.Items)
            {
                if (data is not null) ConfigurePresentation?.Invoke(typeof(T), column, data);
                if (isCatalog && catalogMinWidth is double minimum) column.MinWidth = minimum;
                column.CustomOperators = FilterOperators.For(column.ValueType);
            }
            return columns.Items;
        }) { CatalogDefault = catalogDefault, CatalogCreationKeys = catalogCreationKeys, CatalogCreate = catalogCreate, CatalogDelete = catalogDelete, CatalogBulkEdit = catalogBulkEdit, CatalogHistoryRestore = catalogHistoryRestore,
            CatalogAssignmentFields = catalogAssignmentFields ?? [], CatalogReplacement = catalogReplacement, EditCatalogFieldSettings = editCatalogFieldSettings, ConfigureMenu = services =>
        {
            var columns=new Columns<T>(); configure(services,columns); return columns.ContextMenu;
        } };
        _byType.Add(typeof(T), registration);
        if (!isProjection) _byName.Add(objectType, registration);
    }
    public ModelRegistration Get(Type type) => _byType.TryGetValue(type, out var result) ? result : throw new InvalidOperationException("Unregistered model: " + type.FullName);
    public bool Contains(Type type) => _byType.ContainsKey(type);
    public ModelRegistration Get(string objectType) => _byName.TryGetValue(objectType, out var result) ? result : throw new InvalidOperationException("Unregistered ObjectType: " + objectType);
    public IReadOnlyCollection<ModelRegistration> All => _byName.Values;
}
