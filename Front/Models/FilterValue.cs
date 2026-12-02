namespace Front.Models;

public class FilterValue
{
    /// <summary>
    /// Операция фильтра
    /// </summary>
    public string? Operation { get; set; }
    /// <summary>
    /// Значения фильтра
    /// </summary>
    public string[] Values { get; set; } = [];
}