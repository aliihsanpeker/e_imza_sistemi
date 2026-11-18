using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EImza.Api.Auth;

/// <summary>
/// İlk-giriş parola değişimini SUNUCU tarafında zorlar: token'da must_change_pwd=true
/// olan bir kullanıcı, parolasını değiştirmeden yalnızca change-password ucunu çağırabilir;
/// diğer tüm yetkili işlemler 403 (password_change_required) ile reddedilir.
/// </summary>
public class PasswordChangeGuardFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        var mustChange = user.Identity?.IsAuthenticated == true
            && user.FindFirstValue("must_change_pwd") == "true";

        if (mustChange && !IsChangePasswordAction(context))
        {
            context.Result = new ObjectResult(new
            {
                error = new
                {
                    code = "password_change_required",
                    message = "Devam etmeden önce başlangıç parolasını değiştirmelisiniz."
                }
            })
            { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }

        await next();
    }

    private static bool IsChangePasswordAction(ActionExecutingContext context) =>
        context.ActionDescriptor is ControllerActionDescriptor d
        && d.ControllerName == "Auth"
        && d.ActionName == "ChangePassword";
}
