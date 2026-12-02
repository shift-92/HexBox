using System.Text;

namespace Worker.Services;

public class BackService(ILogger<BackService> logger, IHttpClientFactory httpClientFactory, TokenService token, IConfiguration configuration)
{
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly TokenService _token = token;
    private readonly ILogger<BackService> _logger = logger;
    private readonly string? _url = configuration.GetSection("BackUrl").Value;

    private async Task<string> SendToBack(HttpMethod method, string endpoint, string? content = null, TimeSpan? timeout = null, CancellationToken ct = default)
    {
        using var client = _httpClientFactory.CreateClient("Outer");
        if (timeout.HasValue) client.Timeout = timeout.Value;
        using var request = new HttpRequestMessage(method, $"{_url}/api/{endpoint}");
        request.Headers.Add("Authorization", $"Bearer {await _token.GetToken()}");
        request.Headers.Add("cmdb-user", "worker");
        if (content != null) request.Content = new StringContent(content, Encoding.UTF8, "application/json");
        using var response = await client.SendAsync(request, ct);
        var result = await response.Content.ReadAsStringAsync(ct);
        return response.IsSuccessStatusCode ? result : throw new Exception(result);
    }

    public async Task UpdateWorkerState(string name, string state, string? filter = null, CancellationToken ct = default)
        => await SendToBack(HttpMethod.Post, $"System/UpdateWorkerState/{name}{(filter == null ? "" : $"?filter={Uri.EscapeDataString(filter)}")}", state, null, ct);

    public async Task<string> GetWorkerStates(CancellationToken ct = default)
    {
        try
        {
            return await SendToBack(HttpMethod.Get, "System/GetWorkerStates", null, null, ct);
        }
        catch
        {
            return "[]";
        }
    }

    public async Task ClearApiLog(CancellationToken ct = default) => await SendToBack(HttpMethod.Delete, "System/ClearApiLog", null, new TimeSpan(0, 10, 0), ct);

    public async Task UpdateOut(string type, CancellationToken ct = default) => await SendToBack(HttpMethod.Put, $"{type}/UpdateOut?force=true", null, new TimeSpan(0, 10, 0), ct);
}