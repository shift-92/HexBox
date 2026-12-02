namespace Front.UniversalTables.Models;

public enum TableMode { Live, Ticket }
public readonly record struct TableKey(string ObjectType, Guid Id);
public readonly record struct CellKey(TableKey Entity, string ColumnId);
public sealed record TableContext(TableMode Mode, Guid UserId, Guid? TicketId = null)
{
    public bool IsCatalog { get; init; }
    public string SettingsType(string objectType) => Mode == TableMode.Ticket ? "Ticket" + objectType : (IsCatalog ? "Catalog" : "Passport") + objectType;
    public string OperationScope(TableKey entity) => Mode == TableMode.Ticket ? "ticket:" + (TicketId ?? throw new InvalidOperationException("Необходимо указать TicketId.")) : "live:" + entity.ObjectType + ":" + entity.Id;
}

public sealed record CellDifference(bool Changed, object? Before, object? After)
{
    public static CellDifference None { get; } = new(false, null, null);
}
public sealed record RowState(bool IsDeleted, bool IsAdded);
public sealed record TableNotice(DateTimeOffset Time, string Message, bool IsError, Guid? ActionId = null)
{
    internal int? AffectedRows { get; init; }
}
public sealed record ReferenceOption(Guid Id, string Label, bool Selectable = true)
{
    internal static ReferenceOption FromModel(Common.Interfaces.Models.IModel row) =>
        new(row.Id, row.ToString() ?? row.Id.ToString()) { Item = row, Description = row.ToDescription() };

    public object? Item { get; init; }
    public string? Description { get; init; }
    internal string? DirectoryPath { get; init; }
}
public sealed record DependencyGroup(string Title, string ChildObjectType, string ForeignKey, Guid ParentId, int Count);
public sealed record DependencyEffect(string Title, TableKey Entity, IReadOnlyList<string> ClearedLinks);
public sealed record DeletePreview(bool Allowed, string? Reason, IReadOnlyList<DependencyGroup> Dependencies, IReadOnlyList<TableKey> Affected, string? Version = null)
{
    public IReadOnlyList<DependencyEffect> Effects { get; init; } = [];
    public Common.Models.CatalogDeleteDependencies? CatalogDependencies { get; init; }
}
public sealed record DataInvalidation(IReadOnlySet<string> ObjectTypes, long Version);
