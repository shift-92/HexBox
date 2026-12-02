using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using System.Reflection;

namespace Back.Controllers.Generator;

public class GenericControllerFeatureProvider : IApplicationFeatureProvider<ControllerFeature>
{
    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        var controllers = feature.Controllers.Select(x =>
        {
            var baseType = x.AsType().BaseType;
            if (baseType != null && baseType.IsGenericType && baseType.GetGenericTypeDefinition() == typeof(CmdbControllerBase<>)) return baseType.GetGenericArguments()[0];
            return null;
        }).OfType<Type>().ToArray();
        foreach (var dataType in Data.DataTypes)
        {
            if (controllers.Any(x => x.Equals(dataType.Value.Type))) continue;
            var typeInfo = typeof(CmdbControllerBase<>).MakeGenericType(dataType.Value.Type).GetTypeInfo();
            if (!feature.Controllers.Contains(typeInfo)) feature.Controllers.Add(typeInfo);
        }
    }
}