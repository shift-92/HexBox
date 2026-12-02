using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Worker.Services;

public class TokenService(IHttpClientFactory httpClientFactory, IConfiguration configuration)
{
    private Result? _token;
    private bool _load;

    public async Task<string> GetToken()
    {
        while (_load) await Task.Delay(100);
        if (_token == null || !IsValid(_token.AccessToken)) _token = await GetKeyCloakResult();
        if (_token == null) throw new Exception("Не удалось получить токен");
        return _token.AccessToken;
    }

    private async Task<Result?> GetKeyCloakResult()
    {
        _load = true;
        try
        {
            using var httpClient = httpClientFactory.CreateClient("cmdb");
            var form = new Dictionary<string, string?>()
            {
                { "grant_type", "client_credentials" },
                { "client_id", configuration["Token:ClientId"] },
                { "client_secret", EncryptionService.Decrypt(configuration["Cmdb:Token"] ?? throw new Exception("Не найден Токен."), "access", "cmdb") }
            };
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{configuration["Token:Issuer"]}/protocol/openid-connect/token") { Content = new FormUrlEncodedContent(form) };
            using var response = await httpClient.SendAsync(request);
            var result = await response.Content.ReadAsStringAsync();
            return response.IsSuccessStatusCode ? JsonSerializer.Deserialize(result, typeof(Result), ResultContext.Default) as Result : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            _load = false;
        }
    }

    private static bool IsValid(string token)
    {
        JwtSecurityToken jwtSecurityToken;
        try
        {
            jwtSecurityToken = new JwtSecurityToken(token);
        }
        catch
        {
            return false;
        }
        return jwtSecurityToken.ValidTo > DateTime.UtcNow.AddSeconds(10);
    }
}

public class Result
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;
}

[JsonSourceGenerationOptions, JsonSerializable(typeof(Result))]
public partial class ResultContext : JsonSerializerContext
{
}