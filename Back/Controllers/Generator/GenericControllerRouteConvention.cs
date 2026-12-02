using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Back.Controllers.Generator;

public class GenericControllerRouteConvention : IControllerModelConvention
{
    public void Apply(ControllerModel controller)
    {
        if (controller.ControllerType.IsGenericType && controller.ControllerType.GetGenericTypeDefinition() == typeof(CmdbControllerBase<>))
        {
            var type = controller.ControllerType.GetGenericArguments()[0];
            var name = Data.DataNameTypes.TryGetValue(type, out var typeName) ? typeName : throw new Exception(string.Format("Не зарегистрирован тип '{0}'.", type.Name));
            controller.ControllerName = name;
            foreach (var selector in controller.Selectors) selector.AttributeRouteModel = new AttributeRouteModel(new RouteAttribute($"api/{name.ToLower()}"));
        }
    }
}