using Common.Interfaces.Models;

namespace Front.Models.Cmdb.ItSystem;

public sealed class PassportAssignment<T> : IModel where T : class, IModel, new()
{
    private static readonly T Model = new();
    public Guid Id { get; set; }
    public Guid? UserId { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }

    public string GetObjectType() => Model.GetObjectType();
    public string GetObjectName() => Model.GetObjectName();
    public override string ToString() => Name;
    public string ToDescription() => Description;
}
