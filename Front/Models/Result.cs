namespace Front.Models;

public class Result<T>
{
    /// <summary>
    /// Номер страницы
    /// </summary>
    public int? CurrentPage { get; set; }
    /// <summary>
    /// Размер страницы
    /// </summary>
    public long PageSize { get; set; }
    /// <summary>
    /// Текущее количество
    /// </summary>
    public long? PageCount { get; set; }
    /// <summary>
    /// Общее количество
    /// </summary>
    public long? Total { get; set; }
    public bool HasMore { get; set; }
    public string? NextCursor { get; set; }
    /// <summary>
    /// Уникальные значения для фильтра
    /// </summary>
    public Dictionary<string, Dictionary<string, long>> FilterValues { get; set; } = [];
    /// <summary>
    /// Контент
    /// </summary>
    public List<T> Content { get; set; } = [];
}
