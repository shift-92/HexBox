namespace Front.UniversalTables.Models;

public sealed record CatalogDeleteTarget(TableKey Row, IReadOnlyDictionary<string, Guid?> Parents, string RowLabel, string ParentLabel, string? ConfirmationMessage = null);

public sealed record TableWindowRequest(Guid WindowId, Type ModelType, string ObjectType, string Title, string? ForeignKey = null, Guid? ParentId = null)
{
    internal string? SourceColumn { get; init; }
    internal Func<IEnumerable<Common.Interfaces.Models.IModel>>? LinkedRows { get; init; }
    public string QueryScope => ParentId is Guid id ? $"Collection.{ObjectType}.{SourceColumn ?? ForeignKey}.{id:D}" : ObjectType;
    public IReadOnlyDictionary<string,object?> FixedValues => ForeignKey is not null && ParentId is Guid id ? new Dictionary<string,object?> { [ForeignKey]=id } : [];
}
