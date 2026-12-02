using Common.Attributes;
using Common.Interfaces.Models;
using Front.UniversalTables.Models;

namespace Front.UniversalTables.Services;

public static class CollectionRelations
{
    internal static Type? ElementType(Type type)
    {
        var collection = type.GetInterfaces().Append(type)
            .FirstOrDefault(candidate => candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(ICollection<>));
        var element = collection?.GetGenericArguments()[0];
        return element is not null && typeof(IModel).IsAssignableFrom(element) ? element : null;
    }

    public static Func<object,bool> FixedFilter(Type childType,string foreignKey,Guid parentId)
    {
        var property=childType.GetProperty(foreignKey) ?? throw new ArgumentException("Unknown FK: "+foreignKey);
        if(property.PropertyType!=typeof(Guid) && property.PropertyType!=typeof(Guid?)) throw new ArgumentException("FK must be Guid/Guid?.");
        return row=>property.GetValue(row) is Guid id && id==parentId;
    }
    public static IReadOnlyList<DependencyGroup> LiveDependencies(TableKey root,TableModelRegistry registry,ITableDataSource data)
    {
        if(data.Context.Mode!=TableMode.Live) throw new InvalidOperationException("Ticket deletion must use its history planner.");
        var model=registry.Get(root.ObjectType);
        var groups=new List<DependencyGroup>();
        foreach(var property in model.Type.GetProperties())
        {
            var type=property.PropertyType;
            if (ElementType(type) is not Type element) continue;
            var attribute=property.CustomAttributes.FirstOrDefault(a=>a.AttributeType.Name==nameof(PredictFieldAttribute))
                ?? throw new InvalidOperationException("Missing PredictField on "+property.Name);
            var fk=attribute.ConstructorArguments.LastOrDefault(a=>a.ArgumentType==typeof(string)).Value as string
                ?? throw new InvalidOperationException("Invalid PredictField on "+property.Name);
            var child = registry.Contains(element) ? registry.Get(element) : registry.Get(Common.Models.Data.DataNameTypes[element]);
            var predicate=FixedFilter(child.Type,fk,root.Id);
            var count=data.Rows(child.Type).Count(predicate);
            if(count>0) groups.Add(new(property.Name,child.ObjectType,fk,root.Id,count));
        }
        return groups;
    }
}