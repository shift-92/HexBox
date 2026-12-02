using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data;
using System.Text;

namespace Back.Db;

public class SessionContext(IHttpContextAccessor httpContextAccessor) : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;
        if (context == null) return await base.SavingChangesAsync(eventData, result, cancellationToken);
        var userId = httpContextAccessor.HttpContext != null && httpContextAccessor.HttpContext.Request.Headers.TryGetValue("cmdb-user-id", out var user) && Guid.TryParse(user.ToString(), out var u) ? u : throw new Exception("Не указан 'cmdb-user-id'.");
        var serviceId = httpContextAccessor.HttpContext != null && httpContextAccessor.HttpContext.Request.Headers.TryGetValue("cmdb-service-id", out var service) && Guid.TryParse(service.ToString(), out var s) ? s : (Guid?)null;
        var auditableEntries = context.ChangeTracker.Entries().Where(e => (e.State == EntityState.Added || e.State == EntityState.Modified) && e.Entity is IAuditable);
        foreach (var entry in auditableEntries)
        {
            var auditable = (IAuditable)entry.Entity;
            auditable.UserBy = userId;
            auditable.ServiceBy = serviceId;
        }
        var deletedEntries = context.ChangeTracker.Entries().Where(e => e.State == EntityState.Deleted && e.Entity is IAuditable).ToList();
        if (deletedEntries.Count > 0)
        {
            var sb = new StringBuilder();
            var parameters = new List<object>();
            int parameterIndex = 0;
            var userParameter = new SqlParameter($"@p{parameterIndex++}", SqlDbType.UniqueIdentifier) { Value = userId };
            parameters.Add(userParameter);
            var serviceParameter = new SqlParameter($"@p{parameterIndex++}", SqlDbType.UniqueIdentifier) { Value = (object?)serviceId ?? DBNull.Value };
            parameters.Add(serviceParameter);
            foreach (var entry in deletedEntries)
            {
                var entityType = entry.Entity.GetType();
                var entityTypeMetadata = context.Model.FindEntityType(entityType);
                if (entityTypeMetadata == null) continue;
                var pkProperties = entityTypeMetadata.FindPrimaryKey()?.Properties;
                var pkProperty = pkProperties != null && pkProperties.Count > 0 ? pkProperties[0] : null;
                if (pkProperty == null) continue;
                var pkName = pkProperty.Name;
                var pkValue = entry.Property(pkName).CurrentValue;
                if (pkValue == null) continue;
                var pkParam = new SqlParameter($"@p{parameterIndex++}", pkValue);
                parameters.Add(pkParam);
                var schema = entityTypeMetadata.GetSchema();
                var tableName = entityTypeMetadata.GetTableName();
                var fullTableName = string.IsNullOrEmpty(schema) ? $"[{tableName}]" : $"[{schema}].[{tableName}]";
                sb.AppendLine($"UPDATE {fullTableName} SET [user_by] = {userParameter.ParameterName}, [service_by] = {serviceParameter.ParameterName} WHERE [{pkName}] = {pkParam.ParameterName};");
            }
            if (sb.Length > 0) await context.Database.ExecuteSqlRawAsync(sb.ToString(), [.. parameters], cancellationToken);
        }
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}