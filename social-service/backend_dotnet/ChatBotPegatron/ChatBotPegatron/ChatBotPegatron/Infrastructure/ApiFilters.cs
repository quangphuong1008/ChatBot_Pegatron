using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ChatBotPegatron.Infrastructure;

/// <summary>
/// Action filter kiểm tra JWT cho các endpoint protected.
/// </summary>
public sealed class JwtAuthorizeFilter(AuthService authService) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Đọc header Authorization và kiểm tra định dạng Bearer.
        var hdr = context.HttpContext.Request.Headers.Authorization.ToString();
        if (!hdr.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            context.Result = new JsonResult(new { error = "unauthorized" }) { StatusCode = StatusCodes.Status401Unauthorized };
            return;
        }

        // Validate token trước khi cho phép vào action.
        var token = hdr["Bearer ".Length..];
        if (!authService.Validate(token))
        {
            context.Result = new JsonResult(new { error = "invalid token" }) { StatusCode = StatusCodes.Status401Unauthorized };
            return;
        }

        await next();
    }
}

/// <summary>
/// Action filter kiểm tra API key cho nhóm internal API.
/// </summary>
public sealed class InternalApiKeyActionFilter(AppConfig config) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Nếu chưa cấu hình key thì cho phép chạy ở chế độ dev.
        if (string.IsNullOrWhiteSpace(config.InternalApiKey))
        {
            await next();
            return;
        }

        var got = context.HttpContext.Request.Headers["X-Internal-Key"].ToString();
        if (got != config.InternalApiKey)
        {
            context.Result = new JsonResult(new { error = "invalid api key" }) { StatusCode = StatusCodes.Status401Unauthorized };
            return;
        }

        await next();
    }
}
