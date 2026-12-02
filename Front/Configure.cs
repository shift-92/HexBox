using Front.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

namespace Front;

public static class Configure
{
    public const string FILES_STORAGE = "/cmdb_storage";

    public static IServiceCollection AddAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CookiePolicyOptions>(options =>
        {
            options.CheckConsentNeeded = _ => false;
            options.MinimumSameSitePolicy = SameSiteMode.None;
        });
        services.AddSingleton<LoginReturnUrlStore>();
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
        }).AddCookie()
        .AddOpenIdConnect(options =>
        {
            options.MetadataAddress = configuration.GetValue<string>("OpenIdConnect:MetadataAddress");
            options.ClientId = configuration.GetValue<string>("OpenIdConnect:ClientId");
            options.RequireHttpsMetadata = false;
            options.ResponseType = OpenIdConnectResponseType.Code;
            options.GetClaimsFromUserInfoEndpoint = true;
            options.SaveTokens = true;
            options.MapInboundClaims = true;
            options.Scope.Clear();
            options.Scope.Add("openid");

            options.Events = new OpenIdConnectEvents
            {
                OnRedirectToIdentityProvider = context =>
                {
                    // A direct challenge on a protected page also carries its query in RedirectUri.
                    if (context.Properties.RedirectUri is { } url && url != "/")
                    {
                        var store = context.HttpContext.RequestServices.GetRequiredService<LoginReturnUrlStore>();
                        context.Properties.Items[LoginReturnUrlStore.PropertyKey] = store.Save(url).ToString("N");
                        context.Properties.RedirectUri = "/";
                    }
                    return Task.CompletedTask;
                },
                OnTicketReceived = context =>
                {
                    if (context.Properties!.Items.Remove(LoginReturnUrlStore.PropertyKey, out var value)
                        && Guid.TryParse(value, out var key))
                    {
                        var store = context.HttpContext.RequestServices.GetRequiredService<LoginReturnUrlStore>();
                        context.ReturnUri = store.Take(key);
                    }
                    return Task.CompletedTask;
                },
                OnRemoteFailure = context =>
                {
                    if (context.Failure?.Message == "Correlation failed." || context.Failure?.Message == "OpenIdConnectAuthenticationHandler: message.State is null or empty.")
                    {
                        context.Response.Redirect("/");
                        context.HandleResponse();
                    }
                    return Task.CompletedTask;
                },
                OnAuthenticationFailed = context =>
                {
                    var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                    logger.LogError(context.Exception, "Ошибка аутентификации через Keycloak");
                    context.HandleResponse();
                    string errorMessage = Uri.EscapeDataString(context.Exception.Message);
                    context.Response.Redirect($"/auth-error?message={errorMessage}");
                    return Task.CompletedTask;
                },
                OnTokenValidated = t =>
                {
                    if (t.TokenEndpointResponse != null && t.Properties != null)
                    {
                        t.Properties.ExpiresUtc = new JwtSecurityToken(t.TokenEndpointResponse.AccessToken).ValidTo;
                        t.Properties.IsPersistent = true;
                    }
                    return Task.CompletedTask;
                }
            };
        });
        services.AddScoped<CurrentUserService>();
        return services;
    }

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

    public class RetryPolicyLoop : IRetryPolicy
    {
        public TimeSpan? NextRetryDelay(RetryContext retryContext) => TimeSpan.FromSeconds(10);
    }
}
