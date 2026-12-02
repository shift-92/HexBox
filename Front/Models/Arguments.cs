namespace Front.Models;

public class Arguments
{
    /// <summary>
    /// Свойство и фильтр для него
    /// </summary>
    public Dictionary<string, FilterValue>? Where { get; set; }
    /// <summary>
    /// Сортировка
    /// </summary>
    public string? Order { get; set; }
    /// <summary>
    /// Список свойств для возврата
    /// </summary>
    public string[]? Select { get; set; }
    /// <summary>
    /// Номер страницы
    /// </summary>
    public int? Page { get; set; }
    /// <summary>
    /// Размер страницы
    /// </summary>
    public int? Size { get; set; }
    /// <summary>
    /// Список свойств для которых нужно вернуть все уникальные значения и их количество
    /// </summary>
    public string[]? FilterValues { get; set; }
}