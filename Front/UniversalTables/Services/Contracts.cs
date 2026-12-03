using Front.UniversalTables.Models;

namespace Front.UniversalTables.Services;

// All methods accessing cache/state run on the Blazor circuit unless the application explicitly provides synchronization.
public interface ITableDataSource
{
    TableContext Context { get; }
    TableEventLog? EventLog => null;
    bool IsCatalogCreation => false;
    bool CanReadField(Type type, string property) => true;
    bool CanReadReferenceType(Type type) => true;
    bool CanWriteField(Type type, string property) => false;
    bool CanReadCollection(Type elementType, string foreignKey) => CanReadField(elementType, foreignKey);
    bool CanReadCollectionField(Type type, string field) => CanReadField(type, field);
    bool CanReadCollectionItem(Common.Interfaces.Models.IModel item) => true;
    IReadOnlyList<object> Rows(Type registeredType);
    // In Ticket mode: merge cache and state by Id, state wins, tombstones suppress cache entries.
    IReadOnlyList<ReferenceOption> ReferenceOptions(Type registeredType);
    IReadOnlyDictionary<Guid, string> ExportReferenceLabels(Type type) =>
        ReferenceOptions(type).ToDictionary(option => option.Id, option => option.Label);
    ReferenceOption? ResolveReference(Type registeredType, Guid id);
    Common.Interfaces.Models.IModel? FindReadableItem(Type type, Guid id) =>
        ResolveReference(type, id)?.Item as Common.Interfaces.Models.IModel;
    IEnumerable<ReferenceOption> EditReferenceOptions(Type type) => ReferenceOptions(type);
    ReferenceOption? ResolveEditReference(Type type, Guid id) => ResolveReference(type, id);
    RowState GetRowState(TableKey key);
    CellDifference GetDifference(CellKey key);
    bool IsRequiredField(string objectType, string field) => false;
    bool IsMissingField(CellKey key) => false;
    // A typed snapshot lets column templates render the previous value just like a table cell.
    object? GetOriginalRow(TableKey key) => null;
    bool CanEdit(TableKey key);
    bool CanDelete(TableKey key) => CanEdit(key);
    bool CanRestore(TableKey key) => Context.Mode == TableMode.Ticket && GetRowState(key).IsDeleted && CanEdit(key);
    event Action<DataInvalidation>? Invalidated;
}

internal interface IDirectorySync
{
    bool CanSynchronize { get; }
    Task SynchronizeAsync(Type directory);
    event Action? Changed;
}

public interface ITableFieldSettings
{
    event Action<string>? FieldSettingsChanged;
    TableFieldSetting? GetFieldSetting(string objectType, string field);
}

public interface ICommandTransport
{
    // Rejected is definitive. A lost response must be Unknown, not Rejected.
    Task<TransportReceipt> SendAsync(CommandEnvelope command, CancellationToken cancellationToken);
    // Raised after local cache/state has applied the corresponding server event.
    event Action<CommandCompletion>? Completed;
    // Null means not yet known, not "rejected". Must not mutate the request.
    Task<CommandCompletion?> GetOutcomeAsync(CommandEnvelope command, CancellationToken cancellationToken);
}

public interface ITableLayoutStore
{
    // A null key requests a reload after the event connection was interrupted.
    event Action<TableLayoutKey?>? Invalidated;
    Task<LayoutSettings> LoadAsync(string settingsType, Guid userId, CancellationToken cancellationToken);
    Task SaveUserAsync(string settingsType, Guid userId, IReadOnlyList<ColumnLayout> columns, CancellationToken cancellationToken);
    Task ResetUserAsync(string settingsType, Guid userId, CancellationToken cancellationToken);
}

public interface IDeletionService
{
    // Live: inspect immediate child collections. Ticket: delegate to history planners.
    Task<DeletePreview> PreviewDeleteAsync(TableKey root, CancellationToken cancellationToken);
    Task<DeletePreview> PreviewDeleteManyAsync(IReadOnlyList<TableKey> roots, CancellationToken cancellationToken) =>
        Task.FromResult(new DeletePreview(false,"Групповое удаление не поддерживается.",[],[]));
    Task<DeletePreview> PreviewRestoreAsync(TableKey root, CancellationToken cancellationToken);
}

public interface ITableDefaultsProvider
{
    // Explicit field defaults only. UI does not instantiate or mutate domain models.
    IReadOnlyDictionary<string, object?> Defaults(Type modelType, ChangeKind kind);
}

public sealed class EmptyTableDefaultsProvider : ITableDefaultsProvider
{
    public IReadOnlyDictionary<string, object?> Defaults(Type modelType, ChangeKind kind) => new Dictionary<string, object?>();
}
