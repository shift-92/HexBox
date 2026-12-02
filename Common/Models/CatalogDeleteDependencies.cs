namespace Common.Models;

public sealed record CatalogDependencyGroup(string Title, int Count, string[] Labels)
{
    public string? ObjectType { get; init; }
    public string? ForeignKey { get; init; }
}

public sealed record CatalogDeleteDependencies(CatalogDependencyGroup[] Groups, bool HasHiddenDependencies);
