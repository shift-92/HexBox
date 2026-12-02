using Worker.Models;
using Microsoft.AspNetCore.SignalR.Client;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;

namespace Worker.Services;

public class StateService(IConfiguration configuration, TokenService token, ILogger<StateService> logger, BackService back)
{
    private readonly ILogger<StateService> _logger = logger;
    private readonly BackService _back = back;
    private readonly HubConnection _workerHub = new HubConnectionBuilder().WithUrl($"{configuration.GetSection("EventUrl").Value}/workerHub", config =>
    {
        config.AccessTokenProvider = async () => await token.GetToken();
        config.HttpMessageHandlerFactory = _ => Handler.GetHandler(configuration);
    }).WithAutomaticReconnect(new RetryPolicyLoop()).Build();

    private readonly Dictionary<string, Setting?> _settings = new(StringComparer.OrdinalIgnoreCase);

    public void UpdateSetting(Dictionary<string, Setting?> settings)
    {
        foreach (var setting in settings)
            if (_settings.ContainsKey(setting.Key)) _settings[setting.Key] = setting.Value;
            else _settings.Add(setting.Key, setting.Value);
    }

    public Setting? GetSetting(string key) => _settings.TryGetValue(key, out var setting) ? setting : null;

    public async Task UpdateState(string name, int state, Exception? exception = null, string? filter = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var date = DateTime.UtcNow;
            if (exception != null)
            {
                var exceptionString = exception.ToString();
                if (exceptionString.Length > 3000) exceptionString = "Слишком длинная строка, подробности ошибки смотрите в логах Бэкенда.";
                await _back.UpdateWorkerState(name, $"{{\"Name\":\"{name}\",\"State\":{state},\"DateTimeUtc\":\"{date:O}\",\"Exception\":\"{exceptionString}\"}}", state == 3 ? filter : null, cancellationToken);
            }
            else await _back.UpdateWorkerState(name, $"{{\"Name\":\"{name}\",\"State\":{state},\"DateTimeUtc\":\"{date:O}\"}}", null, cancellationToken);
            await SendAsync("WorkerStateHub", [name, state, date], cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError("{ex}", ex);
        }
    }

    private async Task SendAsync(string methodName, object?[] args, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_workerHub.State == HubConnectionState.Disconnected)
                await _workerHub.StartAsync(cancellationToken);

            if (_workerHub.State == HubConnectionState.Connected)
                await _workerHub.SendCoreAsync(methodName, args, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError("{ex}", ex.ToString());
        }
    }
}

public class RetryPolicyLoop : IRetryPolicy
{
    public TimeSpan? NextRetryDelay(RetryContext retryContext) => TimeSpan.FromSeconds(10);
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
            handler.ClientCertificates.Add(X509CertificateLoader.LoadPkcs12FromFile($"{AppContext.BaseDirectory}\\{Environment.MachineName}.pfx",
                configuration.GetSection("CertificatePass").Value ?? throw new Exception("Нет данных по сертификату")));
        return handler;
    }
}