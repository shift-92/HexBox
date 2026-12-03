using Worker;
using Worker.Logger;
using Worker.Services;
using Worker.Workers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting.WindowsServices;

using var logger = new FileLoggerProvider($"{AppContext.BaseDirectory}logs");
try
{
    var options = new WebApplicationOptions { Args = args, ContentRootPath = WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : default };
    var builder = WebApplication.CreateBuilder(options);
    builder.WebHost.UseUrls("http://localhost:1003/");
    if (File.Exists($"{AppContext.BaseDirectory}appsettings.{Environment.MachineName}.json")) builder.Configuration.AddJsonFile($"{AppContext.BaseDirectory}appsettings.{Environment.MachineName}.json").AddEnvironmentVariables();
    else builder.Configuration.AddJsonFile($"{AppContext.BaseDirectory}appsettings.json").AddEnvironmentVariables();
    if (!builder.Environment.IsDevelopment())
    {
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(logger);
        builder.Logging.AddFilter("System", LogLevel.Warning).AddFilter("Microsoft", LogLevel.Warning);
    }
    HexBox.Diagnostics.ApplicationConsole.Register(builder.Logging);
    builder.Host.UseWindowsService();
    builder.Services.AddHttpClient("cmdb").ConfigurePrimaryHttpMessageHandler(x => Handler.GetHandler(builder.Configuration));

    builder.Services.AddSingleton<TokenService>();
    builder.Services.AddSingleton<BackService>();
    builder.Services.AddSingleton<StateService>();
    builder.Services.AddHostedService<StateWorkerService>();
    builder.Services.AddSingleton<HostedService, ClearLogWorker>();
    builder.Services.AddSingleton<HostedService, UserUpdateWorker>();
    builder.Services.AddSingleton<HostedService, GroupUpdateWorker>();
    builder.Services.AddSingleton<HostedService, TeamUpdateWorker>();
    builder.Services.AddSingleton<HostedService, ItSystemUpdateWorker>();
    builder.Services.AddSingleton<HostedService, NetUpdateWorker>();
    var host = builder.Build();
    host.Run();
}
catch (Exception exception)
{
    logger.CreateLogger("Error").LogError(new EventId(), null, "{ex}", exception);
    throw;
}
