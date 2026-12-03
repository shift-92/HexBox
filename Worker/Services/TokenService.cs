using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Worker.Services;

public class TokenService(IHttpClientFactory httpClientFactory, IConfiguration configuration)
{
    private Result? _token;
    private readonly SemaphoreSlim _refresh = new(1, 1);

    public async Task<string> GetToken()
    {
        await _refresh.WaitAsync();
        try
        {
            if (_token == null || !IsValid(_token.AccessToken)) _token = await GetKeyCloakResult();
            return _token.AccessToken;
        }
        finally { _refresh.Release(); }
    }

    private async Task<Result> GetKeyCloakResult()
    {
        var secret = configuration["Token:ClientSecret"];
        if (string.IsNullOrWhiteSpace(secret))
        {
            var encrypted = configuration["Cmdb:Token"];
            if (string.IsNullOrWhiteSpace(encrypted))
                throw new InvalidOperationException("Для Worker требуется Token:ClientSecret или Cmdb:Token.");
            secret = EncryptionService.Decrypt(encrypted, "access", "cmdb");
        }
        using var httpClient = httpClientFactory.CreateClient("cmdb");
        using var form = new FormUrlEncodedContent(new Dictionary<string, string?>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = configuration["Token:ClientId"],
            ["client_secret"] = secret
        });
        using var response = await httpClient.PostAsync($"{configuration["Token:Issuer"]}/protocol/openid-connect/token", form);
        response.EnsureSuccessStatusCode();
        var result = JsonSerializer.Deserialize(await response.Content.ReadAsStringAsync(), ResultContext.Default.Result);
        return result is { AccessToken.Length: > 0 } ? result : throw new InvalidOperationException("Провайдер вернул пустой токен Worker.");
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
