namespace Front.Models;

public class QueryParameters
{
    public string? Where { get; set; }
    public string[]? WhereValues { get; set; }
    public Dictionary<string, System.Text.Json.JsonElement[]>? SelectedValues { get; set; }
    public bool GroupValues { get; set; }
    public int? GroupDateOffsetMinutes { get; set; }
    public string? Order { get; set; }
    public string? Select { get; set; }
    public int? Page { get; set; }
    public string? Cursor { get; set; }
    public int? Size { get; set; }
    public DateTime? History { get; set; }
}
