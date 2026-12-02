using Back.Models.PassWork;
using System.Text;

namespace Back.Services;

public class PassWorkService : IDisposable
{
    private readonly string _url;
    private readonly string _apiKey;
    private readonly string _vaultId;
    private readonly HttpClient _client;
    private string _token = string.Empty;

    public PassWorkService(string url, string apiKey, string vaultId)
    {
        _url = url;
        _apiKey = apiKey;
        _vaultId = vaultId;
        _client = new();
    }

    public PassWorkService(IHttpClientFactory clientFactory, string url, string apiKey, string vaultId)
    {
        _url = url;
        _apiKey = apiKey;
        _vaultId = vaultId;
        _client = clientFactory.CreateClient("cmdb");
    }

    public async Task<Dictionary<string, string?>> GetPasswords()
    {
        await Login();
        var passwords = (await GetListPasswords()).Select(GetPassword);
        await Task.WhenAll(passwords);
        return passwords.ToDictionary(x => $"{x.Result.Name}:Token", x => (string?)x.Result.CryptedPassword);
    }

    public static string Decrypt(string data) => Encoding.UTF8.GetString(Convert.FromBase64String(data));

    private async Task Login()
    {
        var result = await SendPasswordsAsync(HttpMethod.Post, $"auth/login/{_apiKey}");
        _token = result.JsonDeserialize<Login>()?.Data.Token ?? throw new Exception("Не удалось получить токен.");
    }

    private async Task<string[]> GetListPasswords()
    {
        var result = await SendPasswordsAsync(HttpMethod.Get, $"vaults/{_vaultId}/passwords");
        return result.JsonDeserialize<ListPassword>()?.Data.Select(x => x.Id).ToArray() ?? throw new Exception("Не удалось получить список паролей.");
    }

    private async Task<PasswordData> GetPassword(string passwordId)
    {
        var result = await SendPasswordsAsync(HttpMethod.Get, $"passwords/{passwordId}");
        return result.JsonDeserialize<Password>()?.Data ?? throw new Exception("Не удалось получить пароль.");
    }

    private async Task<string> SendPasswordsAsync(HttpMethod method, string endpoint)
    {
        using var response = await _client.SendAsync(new HttpRequestMessage(method, $"{_url}/api/v4/{endpoint}") { Headers = { { "Accept", "application/json" }, { "Passwork-Auth", _token } } });
        var result = await response.Content.ReadAsStringAsync();
        return response.IsSuccessStatusCode ? result : throw new Exception(result);
    }

    public void Dispose()
    {
        _client.Dispose();
        GC.SuppressFinalize(this);
    }
}