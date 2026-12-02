using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Back.Controllers.Generator;

public class GenericControllerActivator : IControllerActivator
{
    public object Create(ControllerContext context)
    {
        var controllerType = context.ActionDescriptor.ControllerTypeInfo.AsType();
        return ActivatorUtilities.CreateInstance(context.HttpContext.RequestServices, controllerType);
    }

    public void Release(ControllerContext context, object controller)
    {
        if (controller is IDisposable disposable) disposable.Dispose();
    }
}