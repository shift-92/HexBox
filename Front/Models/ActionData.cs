namespace Front.Models;

public class ActionData<T> where T : notnull
{
    public string Type { get; set; } = string.Empty;
    public T Id { get; set; } = default!;
    public string Action { get; set; } = string.Empty;
    public Dictionary<string, string?> Fields { get; set; } = [];
    public Dictionary<string, string> Comments { get; set; } = [];
}
