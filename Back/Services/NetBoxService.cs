namespace Back.Services;

public class NetBoxService : IDisposable
{
    private const string DCIM = "dcim";
    private const string IPAM = "ipam";
    private readonly string _url;
    private readonly HttpClient _client;

    public NetBoxService(string url, string token)
    {
        _url = url;
        _client = new();
        _client.DefaultRequestHeaders.Authorization = new("Token", PassWorkService.Decrypt(token));
    }

    public NetBoxService(IHttpClientFactory clientFactory, string url, string token)
    {
        _url = url;
        _client = clientFactory.CreateClient("cmdb");
        _client.DefaultRequestHeaders.Authorization = new("Token", PassWorkService.Decrypt(token));
    }

    public async Task<List<string>> GetVrfs(DateTime last, CancellationToken ct = default) => await GetObjects(IPAM, "vrfs", last, ct);
    public async Task<List<string>> GetSubnets(DateTime last, CancellationToken ct = default) => await GetObjects(IPAM, "prefixes", last, ct);

    /// <summary>
    /// Получить объекты по дате
    /// </summary>
    public async Task<List<string>> GetObjects(string group, string type, DateTime last, CancellationToken ct = default)
    {
        List<string> results = [];
        var next = new NetBox() { Next = $"{_url}/api/{group}/{type}/?last_updated__gt={last:O}&limit=1000" };
        while (next.Next != null && !ct.IsCancellationRequested)
        {
            using var response = await _client.SendAsync(new HttpRequestMessage(HttpMethod.Get, next.Next), ct);
            var result = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode) throw new Exception(result);
            next = result.JsonDeserialize(new NetBox());
            results.Add(result);
        }
        return results;
    }

    public void Dispose()
    {
        _client.Dispose();
        GC.SuppressFinalize(this);
    }

    public class NetBox<T> where T : class
    {
        public T[] Results { get; set; } = [];
    }

    public class NetBox
    {
        public string? Next { get; set; }
    }
}