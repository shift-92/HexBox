using Front.UniversalTables.Services;

namespace Front.UniversalTables.Configuration;

public sealed record ColumnReadPath(string? Label, params ColumnReadRequirement[] Requirements)
{
    internal bool Allows(ITableDataSource data)
    {
        foreach (var requirement in Requirements)
            if (!requirement.Allows(data)) return false;
        return true;
    }
}

public sealed class ColumnReadRequirement
{
    public Type ModelType { get; }
    // A null field denotes model access in the catalog (including access through a readable field).
    public string? FieldName { get; }
    private readonly Func<ITableDataSource, bool> _allows;

    private ColumnReadRequirement(Type type, string? field, Func<ITableDataSource, bool> allows)
        => (ModelType, FieldName, _allows) = (type, field, allows);

    internal bool Allows(ITableDataSource data) => _allows(data);

    public static ColumnReadRequirement Model(Type type) => new(type, null, data => data.CanReadReferenceType(type));
    public static ColumnReadRequirement Field(Type type, string field) => new(type, field, data => data.CanReadField(type, field));
    public static ColumnReadRequirement CollectionField(Type type, string field) => new(type, field, data => data.CanReadCollectionField(type, field));
    internal static ColumnReadRequirement Collection(CollectionBinding relation) =>
        new(relation.ElementType, null, data => data.CanReadCollection(relation.ElementType, relation.ForeignKey));
}
