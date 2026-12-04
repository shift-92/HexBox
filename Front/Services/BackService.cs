using Front.Models;
using Common.Models.History;
using Common.Models.ItSystem;
using System.Text;
using System.Text.Json;

namespace Front.Services;

public class BackService(IHttpClientFactory httpClientFactory, CurrentUserService currentUser, IConfiguration config, TokenService token)
{
    private readonly string _url = config.GetSection("BackUrl").Value ?? throw new Exception("Не найден BackUrl.");

    private string ApiUrl(string path) => $"{_url}/api/{path}";

    private async Task<string> Return(HttpMethod method, string url, string? content = null, TimeSpan? timeout = null, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(method, ApiUrl(url));
        request.Headers.Add("Authorization", $"Bearer {await token.GetToken()}");
        if (content != null) request.Content = new StringContent(content, Encoding.UTF8, "application/json");
        request.Headers.Add("cmdb-address", currentUser.Ip);
        request.Headers.Add("cmdb-user", string.IsNullOrEmpty(currentUser.Login) ? "web" : currentUser.Login);
        request.Headers.Add("cmdb-user-id", currentUser.UserId.ToString());
        request.Headers.Add("cmdb-session-id", currentUser.SessionId.ToString());
        using var client = httpClientFactory.CreateClient("cmdb");
        if (timeout.HasValue) client.Timeout = timeout.Value;
        using var response = await client.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            throw new HttpRequestException("Недостаточно прав доступа.", null, response.StatusCode);
        var result = await response.Content.ReadAsStringAsync(ct);
        return response.IsSuccessStatusCode ? result : throw new HttpRequestException(result, null, response.StatusCode);
    }

    private async Task<string> Return(HttpMethod method, string url, CancellationToken ct = default) => await Return(method, url, null, null, ct);

    private async Task<string> Return(HttpMethod method, string url, string content, CancellationToken ct = default) => await Return(method, url, content, null, ct);

    public Task<string> Get(string path, QueryParameters? parameters = null, CancellationToken ct = default) =>
        parameters is null ? Return(HttpMethod.Get, path, ct) : Return(HttpMethod.Get, path, parameters.JsonSerializeIgnore(), ct);

    public async Task<string> Add(string path, string item, CancellationToken ct = default) => await Return(HttpMethod.Post, $"{path}/Add", item, ct);

    public async Task<string> Update(string path, string item, CancellationToken ct = default) => await Return(HttpMethod.Put, $"{path}/Update", item, ct);

    public async Task<string> AddOrUpdate(string path, string item, CancellationToken ct = default) => await Return(HttpMethod.Post, $"{path}/AddOrUpdate", item, ct);

    public async Task<string> Delete(string path, object id, CancellationToken ct = default) => await Return(HttpMethod.Delete, $"{path}/Delete/{id}", ct);

    public async Task<HashSet<Guid>> GetBulkDeleteDependencies(string objectType, Guid[] ids, CancellationToken ct) =>
        JsonSerializer.Deserialize<HashSet<Guid>>(await Return(HttpMethod.Post, $"{objectType}/CatalogDeleteDependencies", JsonSerializer.Serialize(ids), ct))
        ?? throw new InvalidOperationException("Не удалось получить зависимости.");

    public async Task<string> Action(string path, string action, object? id = null, CancellationToken ct = default, Guid? actionId = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_url}/api/{path}/Action{(id != null ? $"/{id}" : "")}");
        request.Headers.Add("Authorization", $"Bearer {await token.GetToken()}");
        request.Content = new StringContent(action, Encoding.UTF8, "application/json-patch+json");
        if (actionId.HasValue) request.Headers.Add("cmdb-action-id", actionId.Value.ToString());
        request.Headers.Add("cmdb-address", currentUser.Ip);
        request.Headers.Add("cmdb-user", string.IsNullOrEmpty(currentUser.Login) ? "web" : currentUser.Login);
        request.Headers.Add("cmdb-user-id", currentUser.UserId.ToString());
        request.Headers.Add("cmdb-session-id", currentUser.SessionId.ToString());
        using var client = httpClientFactory.CreateClient("cmdb");
        using var response = await client.SendAsync(request, ct);
        var result = await response.Content.ReadAsStringAsync(ct);
        return response.IsSuccessStatusCode ? result : throw ActionError(result, response.StatusCode);
    }

    internal sealed class ActionException(ResultError error, System.Net.HttpStatusCode status)
        : HttpRequestException(error.Message, null, status)
    {
        public ResultError Error { get; } = error;
    }

    private static ActionException ActionError(string body, System.Net.HttpStatusCode status) =>
        new(status == System.Net.HttpStatusCode.Forbidden ? new ResultError { Message = "Недостаточно прав доступа." } : ResultError.Parse(body), status);

    public async Task<string> BulkAction(string path, List<BulkItem> bulkItems, CancellationToken ct = default, Guid? actionId = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_url}/api/{path}/BulkAction");
        if (actionId.HasValue) request.Headers.Add("cmdb-action-id", actionId.Value.ToString());
        request.Headers.Add("Authorization", $"Bearer {await token.GetToken()}");
        request.Content = new StringContent(bulkItems.JsonSerialize(), Encoding.UTF8, "application/json");
        request.Headers.Add("cmdb-address", currentUser.Ip);
        request.Headers.Add("cmdb-user", string.IsNullOrEmpty(currentUser.Login) ? "web" : currentUser.Login);
        request.Headers.Add("cmdb-user-id", currentUser.UserId.ToString());
        request.Headers.Add("cmdb-session-id", currentUser.SessionId.ToString());
        using var client = httpClientFactory.CreateClient("cmdb");
        using var response = await client.SendAsync(request, ct);
        var result = await response.Content.ReadAsStringAsync(ct);
        if (response.IsSuccessStatusCode) return result;
        if (actionId.HasValue) throw ActionError(result, response.StatusCode);
        throw new Exception(result);
    }

    #region Ticket

    public async Task<TicketDto> GetItSystemFromTicket(Guid itSystemId, bool add, CancellationToken ct = default) => (await Return(HttpMethod.Post, $"ticket/ItSystem/{itSystemId}?add={add}", ct)).JsonDeserialize(new TicketDto(null, itSystemId));

    public async Task<RuleTicketDto[]> GetRuleTickets(string ruleType, Guid[] ids, CancellationToken ct) =>
        JsonSerializer.Deserialize<RuleTicketDto[]>(await Return(HttpMethod.Post, $"ticket/rule-history/{ruleType}",
            JsonSerializer.Serialize(ids), ct), ChangeJson.Options) ?? throw new InvalidOperationException("API вернул пустой ответ.");

    public async Task<TicketInfoDto> GetTicket(Guid ticketId, CancellationToken ct = default)
        => JsonSerializer.Deserialize<TicketInfoDto>(await Return(HttpMethod.Get, $"ticket/{ticketId}", ct), ChangeJson.Options) ?? throw new InvalidOperationException("API вернул пустой ответ.");

    public async Task<HistoryPageDto> GetTicketActions(Guid ticketId, long afterSequence, CancellationToken ct = default, bool includeRequirements = false)
        => JsonSerializer.Deserialize<HistoryPageDto>(await Return(HttpMethod.Get, $"ticket/{ticketId}/actions?afterSequence={afterSequence}&take=200&includeRequirements={includeRequirements}", ct), ChangeJson.Options) ?? throw new InvalidOperationException("API вернул пустой ответ.");

    public async Task<StoredAction> SubmitTicketAction(ChangeCommand command, CancellationToken ct = default)
        => JsonSerializer.Deserialize<StoredAction>(await Return(HttpMethod.Post, $"ticket/{command.TicketId}/actions", command.JsonSerialize(), ct), ChangeJson.Options) ?? throw new InvalidOperationException("API вернул пустой ответ.");

    public async Task<StatusTicketResponse> ChangeStatusTicket(Guid ticketId, long expectedSequence, EnumNextStatus nextStatus, string? comment, CancellationToken ct = default, long? expectedStatusSequence = null)
        => JsonSerializer.Deserialize<StatusTicketResponse>(await Return(HttpMethod.Post, $"ticket/{ticketId}/status", new StatusTicketRequest(expectedSequence, nextStatus, comment, ExpectedStatusSequence: expectedStatusSequence).JsonSerialize(), ct), ChangeJson.Options) ?? throw new InvalidOperationException("API вернул пустой ответ.");

    #endregion

    #region User

    /// <summary>
    /// Получить доступы для роли
    /// </summary>
    public async Task<string> GetAccessesToRole(int id, CancellationToken ct = default) => await Return(HttpMethod.Get, $"Role/GetAccesses/{id}", ct);

    /// <summary>
    /// Обновить доступы для роли
    /// </summary>
    public async Task<string> UpdateAccessesToRole(string role, CancellationToken ct = default) => await Return(HttpMethod.Put, "Role/UpdateAccesses", role, ct);

    /// <summary>
    /// Получить настройки пользователя
    /// </summary>
    public async Task<string> GetUserSetting(Guid userId, string type, CancellationToken ct = default) => await Return(HttpMethod.Get, $"User/GetUserSetting/{userId}?type={type}", ct);

    public Task SaveFavoritePages(Common.Models.User.FavoritePagesUpdate update, CancellationToken ct) =>
        Return(HttpMethod.Put, "User/SaveFavoritePages", JsonSerializer.Serialize(update), ct);

    /// <summary>
    /// Добавить или обновить настройки пользователя
    /// </summary>
    public async Task<string> AddOrUpdateUserSetting(string item, CancellationToken ct = default, bool onlyIfMissing = false) =>
        await Return(HttpMethod.Post, onlyIfMissing ? "User/AddOrUpdateUserSetting?onlyIfMissing=true" : "User/AddOrUpdateUserSetting", item, ct);

    /// <summary>
    /// Удалить настройки пользователя
    /// </summary>
    public async Task<string> DeleteUserSetting(string item, CancellationToken ct = default) => await Return(HttpMethod.Post, "User/DeleteUserSetting", item, ct);

    /// <summary>
    /// Обновить пользователей
    /// </summary>
    public Task<string> UpdateUsers(CancellationToken ct = default) =>
        Return(HttpMethod.Put, "User/UpdateOut", timeout: TimeSpan.FromMinutes(10), ct: ct);

    public Task<string> UpdateGroups(CancellationToken ct = default) =>
        Return(HttpMethod.Put, "Group/UpdateOut", timeout: TimeSpan.FromMinutes(10), ct: ct);

    #endregion

    #region System

    public async Task<Common.Models.Sys.ApiLogSummary[]> ReadJournal(long after, CancellationToken ct) =>
        JsonSerializer.Deserialize<Common.Models.Sys.ApiLogSummary[]>(await Return(HttpMethod.Get, $"Diagnostics/Journal?after={after}", ct), JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("Пустой ответ журнала.");

    /// <summary>
    /// Получить содержимое одной записи журнала
    /// </summary>
    public async Task<Common.Models.Sys.ApiLog> GetApiLogEntry(Guid id, CancellationToken ct)
    {
        var query = new QueryParameters { Size = 1, Where = $"Id == Guid(\"{id}\")",
            Select = "new(TraceId, DateTimeUtc, Method, Path, Query, IpService, Service, Ip, User, Request, Response, Status, Duration, Exception)" };
        var result = (await Get(Common.Models.Sys.ApiLog.OBJECT_TYPE, query, ct)).JsonDeserialize<Result<Common.Models.Sys.ApiLog>>();
        return result?.Content.SingleOrDefault() ?? throw new InvalidOperationException("Запись журнала не найдена.");
    }

    /// <summary>
    /// Получить статусы воркеров
    /// </summary>
    public async Task<Common.Models.Sys.WorkerState[]> GetWorkerStates(CancellationToken ct = default) =>
        JsonSerializer.Deserialize<Common.Models.Sys.WorkerState[]>(await Return(HttpMethod.Get, "System/GetWorkerStates", ct), JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("Пустой ответ при загрузке статусов воркеров.");

    /// <summary>
    /// Обновить описание воркера
    /// </summary>
    public async Task<string> UpdateWorkerDescription(string status, CancellationToken ct = default) => await Return(HttpMethod.Put, "System/UpdateWorkerDescription", status, ct);

    /// <summary>
    /// Удалить воркер
    /// </summary>
    public async Task<string> DeleteWorker(string name, CancellationToken ct = default) => await Return(HttpMethod.Delete, $"System/DeleteWorker/{name}", ct);

    /// <summary>
    /// Управление воркером
    /// </summary>
    public async Task<string> ManagerWorker(string name, string action, CancellationToken ct = default) => await Return(HttpMethod.Put, $"System/ManagerWorker?name={name}&action={action}", ct);

    /// <summary>
    /// Получить значения по умолчанию
    /// </summary>
    public async Task<string> GetDefaults(string[] names, CancellationToken ct = default) => await Return(HttpMethod.Get, "System/GetDefaults", names.JsonSerialize(), ct);

    /// <summary>
    /// Обновить значения по умолчанию
    /// </summary>
    public async Task UpdateDefaults(Dictionary<string, string> defaults, CancellationToken ct = default) => await Return(HttpMethod.Post, "System/AddOrUpdateDefaults", defaults.JsonSerialize(), ct);

    /// <summary>
    /// Получить из истории изменений объект
    /// </summary>
    public async Task<string> GetHistoryObject(string type, string key, DateTime date, CancellationToken ct = default)
        => await Return(HttpMethod.Get, $"{History.OBJECT_TYPE}/GetHistoryObject?type={type}&key={key}&date={date:o}", ct);

    /// <summary>
    /// Получить из истории изменений массив объектов
    /// </summary>
    public async Task<string> GetHistoryObjects(string type, string[] mainFields, string mainKey, DateTime date, CancellationToken ct = default)
        => await Return(HttpMethod.Get, $"{History.OBJECT_TYPE}/GetHistoryObjects?type={type}&{string.Join('&', mainFields.Select(x => $"mainFields={x}"))}&mainKey={mainKey}&date={date:o}", ct);

    #endregion

    #region Common

    /// <summary>
    /// Получить метаданные
    /// </summary>
    public async Task<string> Meta(CancellationToken ct = default)
    {
        const string path = "Common/Meta";
        var endpoint = new Uri(ApiUrl(path)).GetComponents(UriComponents.SchemeAndServer | UriComponents.Path, UriFormat.UriEscaped);
        try
        {
            return await Return(HttpMethod.Get, path, ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode is { } status)
        {
            throw new HttpRequestException($"Запрос метаданных GET {endpoint} вернул HTTP {(int)status} ({status}).", null, status);
        }
        catch (HttpRequestException ex)
        {
            throw new HttpRequestException(ex.HttpRequestError, $"Ошибка запроса метаданных GET {endpoint} ({ex.HttpRequestError}).", ex);
        }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException($"Истекло время ожидания метаданных GET {endpoint}.", ex);
        }
    }

    #endregion

    #region Ad

    /// <summary>
    /// Получить группу
    /// </summary>
    public async Task<string> GetGroupByName(string name, CancellationToken ct = default) => await Return(HttpMethod.Get, $"Ad/GetGroupByName?name={name}", ct);

    /// <summary>
    /// Получить группу
    /// </summary>
    public async Task<string> GetGroupById(Guid id, CancellationToken ct = default) => await Return(HttpMethod.Get, $"Ad/GetGroupById?id={id}", ct);

    #endregion

    #region File

    private static string SchemaPath(Guid id, Guid? ticketId) =>
        ticketId.HasValue ? $"ticket/{ticketId}/schema/{id}" : $"{ItSystem.OBJECT_TYPE}/{id}/schema";

    public async Task<PassportSchemaImage> GetSchema(Guid id, Guid? ticketId, CancellationToken ct) =>
        JsonSerializer.Deserialize<PassportSchemaImage>(await Return(HttpMethod.Get, SchemaPath(id, ticketId), ct), JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("Не удалось получить схему.");

    public async Task ChangeSchema(Guid id, Guid? ticketId, PassportSchemaChange change, CancellationToken ct)
    {
        var result = await Return(HttpMethod.Put, SchemaPath(id, ticketId), JsonSerializer.Serialize(change), ct);
        if (ticketId.HasValue && (JsonSerializer.Deserialize<StoredAction>(result, ChangeJson.Options) is not { } action ||
            action.ActionId != change.ActionId || action.TicketId != ticketId))
            throw new InvalidOperationException("Не удалось сопоставить подтверждение с изменением схемы.");
    }

    /// <summary>
    /// Добавить файл
    /// </summary>
    public async Task<string> AddFiles(string path, Dictionary<string, string> files, CancellationToken ct = default) => await Return(HttpMethod.Post, $"Common/AddFiles?path={path}", files.JsonSerialize(), ct);

    /// <summary>
    /// Удалить файл
    /// </summary>
    public async Task<string> DeleteFiles(string path, IEnumerable<string> files, CancellationToken ct = default) => await Return(HttpMethod.Delete, $"Common/DeleteFiles?path={path}", files.JsonSerialize(), ct);

    #endregion
}
