using Back;
using Back.Controllers.Generator;
using Common.Ticket.Engine;
using Common.Ticket.Metadata;
using Common.Ticket.Services;
using EntityFramework.Exceptions.SqlServer;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.OpenApi;
using NLog;
using NLog.Web;
using System.Text.Json.Serialization;

var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();
try
{
    var options = new WebApplicationOptions { Args = args, ContentRootPath = WindowsServiceHelpers.IsWindowsService() ? AppContext.BaseDirectory : default };
    var builder = WebApplication.CreateBuilder(options);
    if (File.Exists($"{AppContext.BaseDirectory}appsettings.{Environment.MachineName}.json"))
        builder.Configuration.AddJsonFile($"{AppContext.BaseDirectory}appsettings.{Environment.MachineName}.json").AddEnvironmentVariables();
    else builder.Configuration.AddJsonFile($"{AppContext.BaseDirectory}appsettings.json").AddEnvironmentVariables();
    builder.Configuration.AddInMemoryCollection(await Configure.GetAccessList(builder.Configuration, logger));
    builder.Configuration.AddInMemoryCollection(await Configure.GetPublicKey(builder.Configuration));
    builder.AddConfigure();
    if (!builder.Environment.IsDevelopment()) builder.Logging.ClearProviders();
    HexBox.Diagnostics.ApplicationConsole.Register(builder.Logging);
    builder.Services.AddScoped<SessionContext>();
    builder.Services.AddDataProtection();
    builder.Services.AddScoped(typeof(DirectorySyncFilter<>));
    builder.Services.AddDbContextFactory<DataContext>(option => option.UseSqlServer(builder.Configuration.GetValue<string>("CmdbConnectionString"), options =>
    {
        options.EnableRetryOnFailure();
        options.MigrationsHistoryTable("migrations");
    }).UseExceptionProcessor());
    BeforeOrAfterConfig.Configure();
    builder.Services.AddControllers(options => options.Conventions.Add(new GenericControllerRouteConvention()))
        .ConfigureApplicationPartManager(manager => manager.FeatureProviders.Add(new GenericControllerFeatureProvider()))
        .ConfigureApiBehaviorOptions(options => options.SuppressModelStateInvalidFilter = true)
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            options.JsonSerializerOptions.Converters.Add(new JsonHelper.BooleanConverter());
            options.JsonSerializerOptions.Converters.Add(new JsonHelper.DateOnlyConverter());
            options.JsonSerializerOptions.Converters.Add(new JsonHelper.DateTimeConverter());
            options.JsonSerializerOptions.Converters.Add(new JsonHelper.DecimalConverter());
        });
    builder.Services.AddSingleton<IControllerActivator, GenericControllerActivator>();
    builder.Host.UseNLog().UseWindowsService();
    builder.WebHost.UseNLog();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddHttpLogging(logging =>
    {
        logging.LoggingFields = HttpLoggingFields.All;
        logging.RequestHeaders.Add("cmdb-ip");
        logging.RequestHeaders.Add("cmdb-service");
        logging.RequestHeaders.Add("cmdb-address");
        logging.RequestHeaders.Add("cmdb-user");
        logging.MediaTypeOptions.AddText("application/javascript");
        logging.RequestBodyLogLimit = 4096;
        logging.ResponseBodyLogLimit = 4096;
        logging.CombineLogs = true;
    });
    builder.Services.AddHttpLoggingInterceptor<CmdbHttpLoggingInterceptor>();
    builder.Services.AddSingleton<DefaultService>();
    builder.Services.AddSingleton<TokenService>();
    //builder.Services.AddSingleton<KafkaProducerService>();
    builder.Services.AddSingleton<ConnectionHub>();
    builder.Services.AddHostedService(services => services.GetRequiredService<ConnectionHub>());
    builder.Services.AddSingleton<PassportSchemaFiles>();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("cmdb", new() { Title = "", Version = "1" });
        options.TagActionsBy(api => [api.ActionDescriptor.RouteValues["controller"] ?? "Default"]);
        options.DocumentFilter<SwaggerReadConventionFilter>();
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "",
            Type = SecuritySchemeType.Http,
            Scheme = JwtBearerDefaults.AuthenticationScheme
        });
        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(JwtBearerDefaults.AuthenticationScheme, document)] = []
        });
    });

    var registry = ModelRegistry.Scan(typeof(ItSystem).Assembly);
    builder.Services.AddSingleton(registry);
    builder.Services.AddScoped<EfRealDataApplier>();
    builder.Services.AddSingleton<EditorStateDiffer>();
    builder.Services.AddSingleton<HistoryEngine>();
    builder.Services.AddSingleton<BulkDeletePlanner>();
    builder.Services.AddSingleton<RestorePlanner>();
    builder.Services.AddSingleton<CommandPlanner>();

    var app = builder.Build();
    app.UseExceptionHandler("/error");

    app.UseHttpLogging();
    app.UseHttpsRedirection();
    app.UseAuthorization();
    app.MapControllers();
    app.UseStaticFiles();
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "CMDB API";
        options.SwaggerEndpoint("/swagger/cmdb/swagger.json", "cmdb");
        options.RoutePrefix = "cmdb";
        options.InjectStylesheet("/swagger-ui/custom.css");
        options.InjectJavascript("/swagger-ui/custom.js");
        options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
    });
    app.Run();
}
catch (Exception exception)
{
    logger.Error(exception, "Ошибка при запуске или работе Back.");
    throw;
}
finally
{
    LogManager.Shutdown();
}
