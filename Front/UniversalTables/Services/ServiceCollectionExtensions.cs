using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Front.UniversalTables.Configuration;

namespace Front.UniversalTables.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUniversalTables(this IServiceCollection services, Action<TableModelRegistry> register, Action<TableOptions>? configure = null)
    {
        var registry = new TableModelRegistry(); register(registry);
        services.AddSingleton(registry);
        var options = new TableOptions();
        configure?.Invoke(options);
        services.AddSingleton(options);
        services.AddScoped<CommandDispatcher>();
        services.AddScoped<TableQueryUrl>();
        services.TryAddScoped<ITableDefaultsProvider, EmptyTableDefaultsProvider>();
        return services;
    }
}
