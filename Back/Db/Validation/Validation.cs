using System.ComponentModel.DataAnnotations;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using IModel = Common.Interfaces.Models.IModel;

namespace Back.Db.Validation;

public static class Validation
{
    private static readonly MethodInfo SetMethod = typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!;

    internal sealed record DependencyQuery(IEntityType Model, IReadOnlyList<IProperty> Fields, IQueryable Rows, string? ForeignKey = null);

    internal static IEnumerable<DependencyQuery> DependentRows(EntityEntry parent, bool catalog)
    {
        foreach (var foreignKey in parent.Metadata.GetReferencingForeignKeys())
        {
            var type = foreignKey.DeclaringEntityType.ClrType;
            var rows = (IQueryable)SetMethod.MakeGenericMethod(type).Invoke(parent.Context, null)!;
            var predicate = string.Join(" && ", foreignKey.Properties.Select((field, i) => $"{field.Name} == @{i}"));
            var values = foreignKey.PrincipalKey.Properties.Select(field => parent.Property(field.Name).OriginalValue).ToArray();
            yield return new(foreignKey.DeclaringEntityType, foreignKey.Properties, rows.Where(predicate, values),
                foreignKey.Properties.Count == 1 && foreignKey.PrincipalKey == parent.Metadata.FindPrimaryKey() ? foreignKey.Properties[0].Name : null);
        }
        if (catalog && parent.Entity is ItSystem system)
        {
            var model = parent.Context.Model.FindEntityType(typeof(Ticket))!;
            yield return new(model, [model.FindProperty(nameof(Ticket.MainObjectKey))!, model.FindProperty(nameof(Ticket.MainObjectType))!],
                parent.Context.Set<Ticket>().Where(ticket => ticket.MainObjectType == ItSystem.OBJECT_TYPE && ticket.MainObjectKey == system.Id));
        }
        if (catalog && parent.Entity is Subnet subnet)
        {
            var model = parent.Context.Model.FindEntityType(typeof(Ip))!;
            yield return new(model, [model.FindProperty(nameof(Ip.Address))!], UncoveredIps(parent.Context, subnet));
        }
    }

    internal static IQueryable<Ip> UncoveredIps(DbContext db, Subnet subnet)
    {
        var entry = db.Entry(subnet);
        var start = entry.Property(x => x.Start).OriginalValue;
        var end = entry.Property(x => x.End).OriginalValue;
        var otherSubnets = db.Set<Subnet>().Where(other => other.Id != subnet.Id);
        return db.Set<Ip>().Where(ip => start < ip.Value && ip.Value < end &&
            !otherSubnets.Any(other => other.Start < ip.Value && ip.Value < other.End));
    }

    internal static async Task RequireNoDependentsAsync(EntityEntry parent, bool catalog)
    {
        var dependencies = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var dependency in DependentRows(parent, catalog))
        {
            var type = dependency.Model.ClrType;
            if (await dependency.Rows.Cast<object>().AnyAsync())
                dependencies.Add(type.GetCustomAttribute<DisplayAttribute>()?.Name ?? type.Name);
        }
        if (dependencies.Count > 0)
            throw new Extensions.ValidationException([new ValidationError { Field = nameof(IModel.Id),
                Message = $"Сначала удалите или отвяжите зависимые записи отдельными операциями: {string.Join(", ", dependencies)}." }]);
    }

    public static async Task NeverDeleteUsed<T>(this DataContext context, Expression<Func<T, bool>> any, string name) where T : class, IModel, new()
    {
        if (await context.Set<T>().AnyAsync(any))
        {
            var t = new T();
            throw new Extensions.ValidationException(nameof(IModel.Id), string.Format(Errors.NEVER_DELETE_USED, name, t.GetObjectName()));
        }
    }
}
