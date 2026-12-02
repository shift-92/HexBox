using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers;

public interface IController<T> where T : class, IModel, new()
{
    /// <summary>
    /// Получить мета данные
    /// </summary>
    IActionResult Meta();

    /// <summary>
    /// Получить
    /// </summary>
    Task<ActionResult<Result<T>>> Get(QueryParameters query, CancellationToken ct = default);

    /// <summary>
    /// Добавить
    /// </summary>
    Task<IActionResult> Add(T item);

    /// <summary>
    /// Обновить
    /// </summary>
    Task<IActionResult> Update(T item);

    /// <summary>
    /// Удалить
    /// </summary>
    Task<IActionResult> Delete(Guid id);

    /// <summary>
    /// Добавить или обновить
    /// </summary>
    Task<IActionResult> AddOrUpdate(T item);

    /// <summary>
    /// Добавить, обновить или удалить
    /// </summary>
    Task<IActionResult> Action(Guid? id, JsonPatchDocument<T> document);

    /// <summary>
    /// Добавить, обновить или удалить
    /// </summary>
    Task<IActionResult> BulkAction(List<CmdbControllerBase<T>.BulkPatchItem> items);
}