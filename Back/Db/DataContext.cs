using System.Data;

namespace Back.Db;

public class DataContext(DbContextOptions<DataContext> options, IServiceProvider provider) : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        var httpContextAccessor = provider.GetService<IHttpContextAccessor>();
        var httpContext = httpContextAccessor?.HttpContext;
        if (httpContext != null)
        {
            var interceptor = httpContext.RequestServices.GetService<SessionContext>();
            if (interceptor != null) optionsBuilder.AddInterceptors(interceptor);
        }
    }

    public Task TransactionAsync(Func<Task> action, IsolationLevel isolationLevel = IsolationLevel.ReadUncommitted)
    {
        return TransactionAsync(async () =>
        {
            await action();
            return true;
        }, isolationLevel);
    }

    public Task<T> TransactionAsync<T>(Func<Task<T>> action, IsolationLevel isolationLevel = IsolationLevel.ReadUncommitted)
    {
        var strategy = Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Database.BeginTransactionAsync(isolationLevel);
            var result = await action();
            await transaction.CommitAsync();
            return result;
        });
    }

    public async Task SaveChangesWithIdentityInsertAsync<T>(CancellationToken ct = default)
    {
        var entityType = Model.FindEntityType(typeof(T)) ?? throw new Exception("Не найдена таблица.");
        var table = $"[{entityType.GetSchema()}].[{entityType.GetTableName()}]";
        await Database.OpenConnectionAsync(ct);
        try
        {
#pragma warning disable EF1003
            await Database.ExecuteSqlRawAsync(string.Format("SET IDENTITY_INSERT {0} ON;", table), ct);
            try
            {
                await SaveChangesAsync(ct);
            }
            finally
            {
                await Database.ExecuteSqlRawAsync(string.Format("SET IDENTITY_INSERT {0} OFF;", table), ct);
            }
#pragma warning restore EF1003
        }
        finally
        {
            await Database.CloseConnectionAsync();
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var configuration = provider.GetRequiredService<IConfiguration>();
        DataContextConfig.OnModelCreating(modelBuilder, configuration);
    }
}
