namespace Front.Models;

public class QueryParameters
{
    public string? Where { get; set; }
    public string? Order { get; set; }
    public string? Select { get; set; }
    public int? Page { get; set; }
    public string? Cursor { get; set; }
    public int? Size { get; set; }
    public DateTime? History { get; set; }
}
