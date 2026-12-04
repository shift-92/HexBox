using Event;
using Event.Logger;
using Microsoft.Extensions.Hosting.WindowsServices;

using var logger = new FileLoggerProvider($"{AppContext.BaseDirectory}logs");
try
{
    var options = new WebApplicationOptions { Args = args, ContentRootPath = WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : default };
    var builder = WebApplication.CreateBuilder(options);
    if (File.Exists($"{AppContext.BaseDirectory}appsettings.{Environment.MachineName}.json")) builder.Configuration.AddJsonFile($"{AppContext.BaseDirectory}appsettings.{Environment.MachineName}.json").AddEnvironmentVariables();
    else builder.Configuration.AddJsonFile($"{AppContext.BaseDirectory}appsettings.json").AddEnvironmentVariables();
    builder.Configuration.AddInMemoryCollection(await Configure.GetPublicKey(builder.Configuration));
    if (!builder.Environment.IsDevelopment())
    {
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(logger);
        builder.Logging.AddFilter("System", LogLevel.Warning).AddFilter("Microsoft", LogLevel.Warning);
    }
    HexBox.Diagnostics.ApplicationConsole.Register(builder.Logging);
    const int eventMessageSize = 1024 * 1024;
    builder.Services.AddSignalR().AddHubOptions<EventHub>(options => options.MaximumReceiveMessageSize = eventMessageSize);
    builder.Services.AddSingleton<ConsoleSources>();
    builder.AddConfigure();
    builder.Host.UseWindowsService();
    var app = builder.Build();
    app.UseHttpsRedirection();
    app.UseRouting();
    app.UseAuthorization();
    app.MapHub<EventHub>("/eventhub", options => options.ApplicationMaxBufferSize = eventMessageSize);
    app.MapHub<WorkerHub>("/workerhub");
    app.Run();
}
catch (Exception exception)
{
    logger.CreateLogger("Error").LogError(new EventId(), null, "{ex}", exception);
    throw;
}
