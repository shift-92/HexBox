using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using NLog;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Data;
using System.Net;
using System.Reflection;
using System.Security.Authentication;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Serialization;

namespace Back;

public static class Configure
{
    public const string AUTHENTICATE_SCHEME = "AuthenticateScheme";
    public const string AUTHENTICATE_SCHEME_SERVICE = "Service";
    public const string AUTHENTICATE_SCHEME_USER = "User";
    public const string AUTHENTICATE_SCHEME_ALL = $"{AUTHENTICATE_SCHEME_SERVICE},{AUTHENTICATE_SCHEME_USER}";
    public const string ROLE_TYPE = "RoleType";
    public const string ROLE_FIELD_TYPE = "RoleFieldType";

    public static void AddConfigure(this WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(serverOptions =>
        {
            serverOptions.Limits.MaxRequestBodySize = 150 * 1024 * 1024;
            serverOptions.ListenAnyIP(1001, listenOption =>
            {
                listenOption.UseHttps(httpsOptions =>
                {
                    if (!builder.Environment.IsDevelopment())
                        httpsOptions.ServerCertificate = X509CertificateLoader.LoadPkcs12FromFile($"{AppContext.BaseDirectory}{Environment.MachineName}.pfx",
                            builder.Configuration.GetSection("CertificatePass").Value ?? throw new Exception("Нет данных по сертификату"),
                            X509KeyStorageFlags.DefaultKeySet | X509KeyStorageFlags.UserKeySet);
                });
            });
        });
        if (!builder.Environment.IsDevelopment()) builder.Services.AddHttpClient("cmdb").ConfigurePrimaryHttpMessageHandler(x => Handler.GetHandler(builder.Configuration));
        else builder.Services.AddHttpClient("cmdb").ConfigurePrimaryHttpMessageHandler(x => new HttpClientHandler() { ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true });

        builder.Services.AddTransient<IClaimsTransformation, ClaimsTransformer>();
        var authenticationBuilder = builder.Services.AddAuthentication(option =>
        {
            option.DefaultAuthenticateScheme = AUTHENTICATE_SCHEME_SERVICE;
            option.DefaultChallengeScheme = AUTHENTICATE_SCHEME_SERVICE;
            option.DefaultScheme = AUTHENTICATE_SCHEME_SERVICE;
        });
        builder.Services.AddAuthorizationBuilder().SetDefaultPolicy(new AuthorizationPolicyBuilder(AUTHENTICATE_SCHEME_SERVICE, AUTHENTICATE_SCHEME_USER).RequireAuthenticatedUser().Build());
        authenticationBuilder.AddJwtBearer(AUTHENTICATE_SCHEME_SERVICE, option =>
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
                OnTokenValidated = context =>
                {
                    return Task.CompletedTask;
                }
            };
        }).AddJwtBearer(AUTHENTICATE_SCHEME_USER, option =>
        {
            option.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateAudience = false,
                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["TokenUser:Issuer"],
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = BuildRSAKey(builder.Configuration["TokenUser:PublicKey"]),
                ValidateLifetime = true
            };
            option.Events = new JwtBearerEvents()
            {
                OnTokenValidated = context =>
                {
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

    public static async Task<Dictionary<string, string?>> GetAccessList(IConfiguration configuration, Logger logger)
    {
        try
        {
            var key = EncryptionService.Decrypt(configuration["Cmdb:ApiKey"] ?? throw new Exception("Не найден ApiKey."), "access", "cmdb");
            var url = configuration.GetSection("PassWork:Url").Value ?? throw new Exception("Не найден PassWork Url.");
            var vaultId = configuration.GetSection("PassWork:VaultId").Value ?? throw new Exception("Не найден PassWork VaultId.");
            using var vaults = new PassWorkService(url, key, vaultId);
            return await vaults.GetPasswords();
        }
        catch (Exception ex)
        {
            logger.Error(ex);
            return [];
        }
    }

    public static async Task<Dictionary<string, string?>> GetPublicKey(IConfiguration configuration)
    {
        Dictionary<string, string?> keys = [];
        using var client = new HttpClient();
        using var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, $"{configuration["Token:Issuer"]}"));
        var result = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new Exception(result);
        keys.Add("Token:PublicKey", result.JsonDeserialize<Key>()?.PublicKey);

        using var response2 = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, $"{configuration["TokenUser:Issuer"]}"));
        result = await response2.Content.ReadAsStringAsync();
        if (!response2.IsSuccessStatusCode) throw new Exception(result);
        keys.Add("TokenUser:PublicKey", result.JsonDeserialize<Key>()?.PublicKey);

        return keys;
    }

    private class Key
    {
        [JsonPropertyName("public_key")]
        public string PublicKey { get; set; } = string.Empty;
    }
}

public class ClaimsTransformer(IConfiguration configuration, IDbContextFactory<DataContext> dataContextFactory, IHttpContextAccessor httpContextAccessor) : IClaimsTransformation
{
    internal static readonly object TrustedServiceUserKey = new();

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal claimsPrincipal)
    {
        ClaimsIdentity claimsIdentity = (ClaimsIdentity)claimsPrincipal.Identity!;
        var userRole = claimsIdentity.FindFirst(claim => claim.Type == "resource_access");
        if (userRole != null && claimsIdentity.IsAuthenticated)
        {
            var iss = claimsIdentity.FindFirst(x => x.Type == "iss")?.Value;
            var service = (claimsIdentity.FindFirst("client_id") ?? claimsIdentity.FindFirst("clientId"))?.Value;
            if (!string.IsNullOrEmpty(iss))
            {
                if (iss.Equals(configuration["TokenUser:Issuer"]) && claimsIdentity.HasClaim(claim => claim.Type.Equals("preferred_username")))
                {
                    var context = dataContextFactory.CreateDbContext();
                    var login = claimsIdentity.FindFirst(claim => claim.Type == "preferred_username")?.Value ?? throw new Exception("Неизвестный пользователь.");
                    var userId = (await context.Set<User>().Where(x => x.Login.Equals(login.ToUpper())).Select(x => new { x.Id }).FirstOrDefaultAsync())?.Id ?? throw new Exception(string.Format("Пользователь '{0}' не найден.", login));
                    httpContextAccessor.HttpContext?.Request.Headers["cmdb-user-id"] = userId.ToString();
                    httpContextAccessor.HttpContext?.Request.Headers["cmdb-user"] = login;
                    httpContextAccessor.HttpContext?.Request.Headers["cmdb-address"] = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.MapToIPv4().ToString();
                    claimsIdentity.AddClaim(new Claim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_USER));
                    claimsIdentity.AddClaim(new Claim(ClaimTypes.Role, DefaultService.ACCESS_USER));

                    var teams = await context.Set<TeamUser>().Where(x => x.UserId.Equals(userId)).Select(x => x.TeamId).ToArrayAsync();
                    var roles = await context.Set<Role>().Include(x => x.Users).Include(x => x.Teams).Include(x => x.Accesses)
                        .Where(x => x.Name.Equals(DefaultService.ALL_USERS) || x.Users.Any(u => u.UserId.Equals(userId)) || x.Teams.Any(t => teams.Contains(t.TeamId))).Select(x => new
                        {
                            x.Name,
                            Accesses = x.Accesses.Select(a => new
                            {
                                a.Access,
                                Level = (int)a.Level
                            }).ToArray()
                        }).ToArrayAsync();
                    foreach (var role in roles)
                    {
                        claimsIdentity.AddClaim(new Claim(Configure.ROLE_TYPE, role.Name));
                        foreach (var access in role.Accesses)
                            claimsIdentity.AddClaim(new Claim(Configure.ROLE_FIELD_TYPE, access.Access, access.Level.ToString(), role.Name));
                    }
                }
                else if (iss.Equals(configuration["Token:Issuer"]) && service is not null)
                {
                    var context = dataContextFactory.CreateDbContext();
                    var serviceId = (await context.Set<Service>().Where(x => x.Name.Equals(service)).Select(x => new { x.Id }).FirstOrDefaultAsync())?.Id ?? throw new Exception(string.Format("Сервис '{0}' не найден.", service));
                    httpContextAccessor.HttpContext?.Request.Headers["cmdb-service-id"] = serviceId.ToString();
                    httpContextAccessor.HttpContext?.Request.Headers["cmdb-service"] = service;
                    httpContextAccessor.HttpContext?.Request.Headers["cmdb-ip"] = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.MapToIPv4().ToString();

                    var accesses = configuration.GetSection("AccessServices").Get<IDictionary<string, string>>();
                    if (accesses != null && accesses.TryGetValue(service, out var user))
                    {
                        if (!Guid.TryParse(httpContextAccessor.HttpContext?.Request.Headers["cmdb-user-id"], out var userId)) httpContextAccessor.HttpContext?.Request.Headers["cmdb-user-id"] = user;
                        if (httpContextAccessor.HttpContext is { } http) http.Items[TrustedServiceUserKey] = http.GetUserId();
                        claimsIdentity.AddClaim(new Claim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_SERVICE));
                        claimsIdentity.AddClaim(new Claim(ClaimTypes.Role, DefaultService.ACCESS));
                        claimsIdentity.AddClaim(new Claim(Configure.ROLE_TYPE, DefaultService.ADMINISTRATOR));
                    }
                    else
                    {
                        if (!Guid.TryParse(httpContextAccessor.HttpContext?.Request.Headers["cmdb-user-id"], out var userId)) throw new Exception("Не указан пользователь.");
                        userId = (await context.Set<User>().Where(x => x.Id.Equals(userId)).Select(x => new { x.Id }).FirstOrDefaultAsync())?.Id ?? throw new Exception(string.Format("Пользователь '{0}' не найден.", userId));
                        claimsIdentity.AddClaim(new Claim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_SERVICE));
                        claimsIdentity.AddClaim(new Claim(ClaimTypes.Role, DefaultService.ACCESS));
            
                        var roles = await context.Set<Role>().Include(x => x.Services).Include(x => x.Accesses)
                            .Where(x => x.Services.Any(s => s.ServiceId.Equals(serviceId))).Select(x => new
                            {
                                x.Name,
                                Accesses = x.Accesses.Select(a => new
                                {
                                    a.Access,
                                    Level = (int)a.Level
                                }).ToArray()
                            }).ToArrayAsync();
                        foreach (var role in roles)
                        {
                            claimsIdentity.AddClaim(new Claim(Configure.ROLE_TYPE, role.Name));
                            foreach (var access in role.Accesses)
                                claimsIdentity.AddClaim(new Claim(Configure.ROLE_FIELD_TYPE, access.Access, access.Level.ToString(), role.Name));
                        }
                    }
                }
            }
        }
        return claimsPrincipal;
    }
}

public class Handler
{
    public static HttpClientHandler GetHandler(IConfiguration configuration)
    {
        var handler = new HttpClientHandler { ClientCertificateOptions = ClientCertificateOption.Manual, SslProtocols = SslProtocols.Tls12 };
        if (Environment.OSVersion.Platform == PlatformID.Win32NT)
        {
            var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
            store.Open(OpenFlags.ReadOnly);
            handler.ClientCertificates.AddRange(store.Certificates);
            store.Close();
        }
        else
            handler.ClientCertificates.Add(X509CertificateLoader.LoadPkcs12FromFile($"{AppContext.BaseDirectory}{Environment.MachineName}.pfx",
                configuration.GetSection("CertificatePass").Value ?? throw new Exception("Нет данных по сертификату")));
        return handler;
    }
}

public sealed class CmdbHttpLoggingInterceptor : IHttpLoggingInterceptor
{
    public ValueTask OnRequestAsync(HttpLoggingInterceptorContext logContext)
    {
        if (logContext.HttpContext.Request.Path.Value?.StartsWith("/api", StringComparison.OrdinalIgnoreCase) != true) logContext.LoggingFields = HttpLoggingFields.None;
        else
        {
            logContext.Parameters.Add(new("Id", logContext.HttpContext.TraceIdentifier));
            logContext.Parameters.Add(new("QueryString", WebUtility.UrlDecode(logContext.HttpContext.Request.QueryString.Value)));
        }
        return default;
    }

    public ValueTask OnResponseAsync(HttpLoggingInterceptorContext logContext)
    {
        var action = logContext.HttpContext.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>();
        if (logContext.HttpContext.Response.StatusCode == 200 && action?.ActionName == nameof(Controllers.Sys.DiagnosticsController.Journal)
            && action.ControllerTypeInfo.AsType() == typeof(Controllers.Sys.DiagnosticsController))
        {
            logContext.LoggingFields = HttpLoggingFields.None;
            logContext.Parameters.Clear();
            return default;
        }
        if (logContext.HttpContext.Response.StatusCode == 200) logContext.TryDisable(HttpLoggingFields.ResponseBody);
        return default;
    }
}

public class SwaggerReadConventionFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        if (swaggerDoc.Tags == null) return;

        foreach (var tag in swaggerDoc.Tags)
        {
            if (!string.IsNullOrWhiteSpace(tag.Name))
            {
                if (SysController(tag, tag.Name)) continue;
                if (Data.DataTypes.TryGetValue(tag.Name, out var typeData))
                {
                    var description = typeData.Type.GetField("OBJECT_NAME", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)?.ToString() ?? throw new Exception(string.Format("У типа '{0}' нет свойства 'OBJECT_NAME'", typeData.Type.Name));
                    tag.Description = description;
                }
            }
        }

        static bool SysController(OpenApiTag tag, string name)
        {
            if (name.Equals("Ad"))
            {
                tag.Description = "Active Directory";
                return true;
            }
            if (name.Equals("Common"))
            {
                tag.Description = "Общий";
                return true;
            }
            if (name.Equals("System"))
            {
                tag.Description = "Ядро";
                return true;
            }
            return false;
        }
    }
}
