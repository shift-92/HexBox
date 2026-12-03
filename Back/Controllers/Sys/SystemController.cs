using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace Back.Controllers.Sys;

/// <summary>
/// Системный
/// </summary>
[Route("api/[controller]")]
[ApiController]
[Authorize]
public class SystemController(ILogger<SystemController> logger, IDbContextFactory<DataContext> dataContextFactory, ConnectionHub hub, DefaultService defaultService) : ControllerBase
{
    /// <summary>
    /// Разово загрузить демонстрационные данные CMDB в среде разработки
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpPost, Route("[action]")]
    public async Task<IActionResult> SeedDemoData([FromServices] IWebHostEnvironment environment, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment()) return NotFound();
        if (!User.HasClaim(Configure.ROLE_TYPE, DefaultService.ADMINISTRATOR)) return Forbid(Configure.AUTHENTICATE_SCHEME_SERVICE);
        if (HttpContext.GetUserId() == Guid.Empty) return BadRequest("Укажите 'cmdb-user-id' для аудита.");

        var count = await DemoDataSeeder.SeedAsync(dataContextFactory, cancellationToken);
        return Ok(new { inserted = count, alreadySeeded = count == 0 });
    }

    [Route("/error"), ApiExplorerSettings(IgnoreApi = true)]
    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    public IActionResult HandleError()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerFeature>();
        logger.LogError(feature?.Error, "Ошибка при обработке {Method} {Path}. RequestId={id}", Request.Method, feature?.Path, HttpContext.TraceIdentifier);
        if (feature?.Error is ValidationException validation) return BadRequest(new { validation.Message, validation.Errors });
        if (!string.IsNullOrEmpty(feature?.Error.Message) && Regexes.IsCyrillic().IsMatch(feature.Error.Message)) return BadRequest(feature.Error.Message);
        return BadRequest(new { message = "Произошла ошибка." });
    }
    /// <summary>
    /// Очистить логи системы
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpDelete, Route("[action]")]
    public async Task<IActionResult> ClearApiLog()
    {
        using var context = dataContextFactory.CreateDbContext();
        var date = DateTime.UtcNow.Date.AddDays(-int.Parse(await defaultService.GetValue("LOG_STORAGE")));
        while (await context.Set<ApiLog>().Where(x => x.DateTimeUtc < date).Take(10000).ExecuteDeleteAsync() > 0) { }
        return Ok();
    }

    /// <summary>
    /// Обновить статус воркера
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpPost, Route("[action]/{name}")]
    public async Task<IActionResult> UpdateWorkerState(string name, [FromBody] WorkerState state)
    {
        using var context = dataContextFactory.CreateDbContext();
        name = name.ToUpper();
        var db = await context.Set<WorkerState>().FirstOrDefaultAsync(x => x.Name.ToUpper().Equals(name));
        if (db == null) context.Add(state);
        else
        {
            db.State = state.State;
            db.DateTimeUtc = state.DateTimeUtc;
            context.Update(db);
        }
        await context.SaveChangesAsync();
        return Ok();
    }

    /// <summary>
    /// Обновить описание воркера
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpPut, Route("[action]")]
    public async Task<IActionResult> UpdateWorkerDescription(WorkerState state)
    {
        using var context = dataContextFactory.CreateDbContext();
        var name = state.Name.ToUpper();
        var db = await context.Set<WorkerState>().FirstOrDefaultAsync(x => x.Name.ToUpper().Equals(name));
        if (db == null) return NotFound("Воркер не найден.");
        db.DisplayName = state.DisplayName;
        db.Description = state.Description;
        var isHub = false;
        if (db.Setting != state.Setting)
        {
            isHub = true;
            db.Setting = state.Setting;
        }
        context.Update(db);
        await context.SaveChangesAsync();
        if (isHub) await hub.SendAsync("WorkerStateHub", [state.Name, "none", state.Setting]);

        return Ok();
    }

    /// <summary>
    /// Получить статусы воркеров
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet, Route("[action]")]
    public async Task<IActionResult> GetWorkerStates()
    {
        using var context = dataContextFactory.CreateDbContext();
        var workers = await context.Set<WorkerState>().AsNoTracking().ToArrayAsync();
        foreach (var worker in workers) worker.DateTimeUtc = DateTime.SpecifyKind(worker.DateTimeUtc, DateTimeKind.Utc);
        return Ok(workers);
    }
    /// <summary>
    /// Удалить воркер
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpDelete, Route("[action]/{name}")]
    public async Task<IActionResult> DeleteWorker(string name)
    {
        using var context = dataContextFactory.CreateDbContext();
        await context.Set<WorkerState>().Where(x => x.Name.Equals(name)).ExecuteDeleteAsync();
        return Ok();
    }

    /// <summary>
    /// Управление воркером
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpPut, Route("[action]")]
    public async Task<IActionResult> ManagerWorker([FromQuery] string name, [FromQuery] string action)
    {
        await hub.SendAsync("WorkerStateHub", [name, action, null]);
        return Ok();
    }

    /// <summary>
    /// Получить значения по умолчанию
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet, Route("[action]")]
    public async Task<IActionResult> GetDefaults([FromBody] string[] keys)
    {
        using var context = dataContextFactory.CreateDbContext();
        return Ok(await context.Set<DefaultSetting>().Where(x => keys.Length == 0 || keys.Select(x => x.ToUpper()).Contains(x.Key)).ToDictionaryAsync(x => x.Key, x => x.Value));
    }

    /// <summary>
    /// Добавить или обновить значения по умолчанию
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpPost, Route("[action]")]
    public async Task<IActionResult> AddOrUpdateDefaults([FromBody] Dictionary<string, string> defaults)
    {
        if (defaults.Any(x => string.IsNullOrWhiteSpace(x.Key) || x.Value == null)) return BadRequest("Ошибка при получении данных.");
        await defaultService.SetValues(defaults.ToDictionary(x => x.Key.ToUpper(), x => x.Value));
        return Ok();
    }

    [AllowAnonymous]
    [HttpPost, Route("[action]")]
    public async Task<IActionResult> Test()
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var rawContent = await reader.ReadToEndAsync();
        await defaultService.SetValue("TEST", rawContent);
        return Ok();
    }
}
