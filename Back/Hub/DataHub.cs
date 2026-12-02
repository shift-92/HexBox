namespace Back.Hub;

public class DataHub<T> where T : notnull
{
    public int Action { get; set; }
    public Guid? ActionId { get; set; }
    public Dictionary<T, string[]> Ids { get; set; } = [];
}
