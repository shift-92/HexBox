namespace Front.UniversalTables.Models;

public sealed record TableExportColumn(string Title, IReadOnlyList<string>? Choices);
public sealed record TableExport(string ObjectType, IReadOnlyList<TableExportColumn> Columns, IEnumerable<object?[]> Rows);
