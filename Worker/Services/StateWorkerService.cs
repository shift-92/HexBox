using Worker.Models;
using Microsoft.AspNetCore.SignalR.Client;
using HexBox.Diagnostics;
using System.Text.Json;

namespace Worker.Services;

public class StateWorkerService(IConfiguration configuration, IServiceProvider services, BackService back, StateService state, TokenService token, ApplicationConsole console) : IHostedService
{
    private readonly IServiceProvider _services = services;
    private readonly BackService _back = back;
    private readonly StateService _state = state;
    private readonly HubConnection _eventHub = new HubConnectionBuilder().WithUrl($"{configuration.GetSection("EventUrl").Value}/eventHub?consoleSource=Worker", config =>
    {
        config.AccessTokenProvider = async () => await token.GetToken();
        config.HttpMessageHandlerFactory = _ => Handler.GetHandler(configuration);
    }).WithAutomaticReconnect(new RetryPolicyLoop()).Build();

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _eventHub.On<ConsoleCursor?, ConsoleBatch>("ReadConsole", console.Read);
        var settings = JsonSerializer.Deserialize(await _back.GetWorkerStates(cancellationToken), WorkerArraySerializerContext.Default.WorkerArray)?
            .ToDictionary(x => x.Name, x => x.Set, StringComparer.OrdinalIgnoreCase) ?? [];
        _state.UpdateSetting(settings);

        foreach (var service in _services.GetServices<HostedService>()) await service.StartAsync(new CancellationToken());

        _eventHub.On<string, string, string?>("WorkerState", async (name, action, setting) =>
        {
            var service = _services.GetServices<HostedService>().Where(x => x.GetType().Name.Equals(name, StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
            if (service == null) return;

            switch (action)
            {
                case "none":
                    var set = setting == null ? null : JsonSerializer.Deserialize(setting, SettingSerializerContext.Default.Setting);
                    _state.UpdateSetting(new Dictionary<string, Setting?> { { name, set } });
                    if (set?.Enable == false) await service.StopAsync(new CancellationToken());
                    break;
                case "start":
                    await service.StartAsync(new CancellationToken());
                    break;
                case "stop":
                    await service.StopAsync(new CancellationToken());
                    break;
                case "restart":
                    await service.StopAsync(new CancellationToken());
                    await service.StartAsync(new CancellationToken());
                    break;
                case "startforce":
                    await service.StopAsync(new CancellationToken());
                    await service.StartForceAsync(new CancellationToken());
                    break;
            }
        });

        while (!cancellationToken.IsCancellationRequested)
        {
            var interval = 1000;
            try
            {
                await _eventHub.StartAsync(cancellationToken);
                break;
            }
            catch
            {
                await Task.Delay(interval, cancellationToken);
            }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _eventHub.DisposeAsync();
    }
}
