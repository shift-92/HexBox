using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Event;

public static class Configure
{
    /// <summary>
    /// Конфигурация
    /// </summary>
    /// <param name="builder"></param>
    public static void AddConfigure(this WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(serverOptions =>
        {
            serverOptions.ListenAnyIP(1002, listenOption =>
            {
                listenOption.UseHttps(httpsOptions =>
                {
                    if (!builder.Environment.IsDevelopment())
                        httpsOptions.ServerCertificate = X509CertificateLoader.LoadPkcs12FromFile($"{AppContext.BaseDirectory}{Environment.MachineName}.pfx",
                            builder.Configuration.GetSection("CertificatePass").Value ?? throw new Exception("Нет данных по сертификату"));
                });
            });
        });

        builder.Services.AddTransient<IClaimsTransformation, ClaimsTransformer>();
        var authenticationBuilder = builder.Services.AddAuthentication(option =>
        {
            option.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            option.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            option.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        });
        builder.Services.AddAuthorizationBuilder().SetDefaultPolicy(new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme).RequireAuthenticatedUser().Build());
        authenticationBuilder.AddJwtBearer(option =>
        {
            option.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = false,
                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["Token:Issuer"],
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = BuildRSAKey(builder.Configuration["Token:PublicKey"]),
                ValidateLifetime = true
            };
            option.Events = new JwtBearerEvents()
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    var path = context.HttpContext.Request.Path;
                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs")) context.Token = accessToken;
                    return Task.CompletedTask;
                },
                OnForbidden = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/eventhub"))
                    {
                        var principal = context.HttpContext.User;
                        var clientId = (principal.FindFirst("client_id") ?? principal.FindFirst("clientId"))?.Value;
                        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<ClaimsTransformer>>();
                        logger.LogWarning(
                            "EventHub access denied. Authenticated: {Authenticated}, service client claim present: {HasClientId}, client mapped to cmdb: {ClientMapped}, resource_access present: {HasResourceAccess}, cmdb role granted: {HasCmdbRole}",
                            principal.Identity?.IsAuthenticated == true,
                            !string.IsNullOrEmpty(clientId),
                            !string.IsNullOrEmpty(clientId) && builder.Configuration[$"AccessServices:{clientId}"] == "cmdb",
                            principal.HasClaim(claim => claim.Type == "resource_access"),
                            principal.IsInRole("cmdb"));
                    }
                    return Task.CompletedTask;
                }
            };
        });
    }

    private static RsaSecurityKey BuildRSAKey(string? publicKeyJWT)
    {
        if (string.IsNullOrWhiteSpace(publicKeyJWT)) throw new Exception("Token_SignKey is null");
        RSA rsa = RSA.Create();
        rsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyJWT), out _);
        return new(rsa);
    }

    public static async Task<Dictionary<string, string?>> GetPublicKey(IConfiguration configuration)
    {
        using var client = new HttpClient();
        var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, $"{configuration.GetValue<string>("Token:Issuer")}"));
        var result = await response.Content.ReadAsStringAsync();
        if (response.IsSuccessStatusCode)
            return new Dictionary<string, string?>() { { "Token:PublicKey", (JsonSerializer.Deserialize(result, typeof(Key), KeyContext.Default) as Key)?.PublicKey } };
        throw new Exception(result);
    }
}

public class Key
{
    [JsonPropertyName("public_key")]
    public string PublicKey { get; set; } = string.Empty;
}

[JsonSourceGenerationOptions, JsonSerializable(typeof(Key))]
public partial class KeyContext : JsonSerializerContext
{
}

public class ClaimsTransformer(IConfiguration configuration) : IClaimsTransformation
{
    private readonly IConfiguration _configuration = configuration;

    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal claimsPrincipal)
    {
        ClaimsIdentity claimsIdentity = (ClaimsIdentity)claimsPrincipal.Identity!;
        var userRole = claimsIdentity.FindFirst(claim => claim.Type == "resource_access");
        var clientId = (claimsIdentity.FindFirst("client_id") ?? claimsIdentity.FindFirst("clientId"))?.Value;
        if (userRole != null && claimsIdentity.IsAuthenticated)
            if (clientId is not null)
            {
                var accesses = _configuration.GetSection("AccessServices").Get<Dictionary<string, string>>();
                if (accesses != null)
                    foreach (var access in accesses)
                    {
                        using var doc = JsonDocument.Parse(userRole.Value);
                        var root = doc.RootElement;
                        if (root.TryGetProperty(access.Key, out var auth) && auth.TryGetProperty("roles", out var roles) && roles.ValueKind == JsonValueKind.Array
                            && roles.EnumerateArray().Select(x => x.GetString()).Contains("ACCESS") && clientId == access.Key)
                            claimsIdentity.AddClaim(new Claim(ClaimTypes.Role, access.Value));
                    }
            }
        return Task.FromResult(claimsPrincipal);
    }
}
