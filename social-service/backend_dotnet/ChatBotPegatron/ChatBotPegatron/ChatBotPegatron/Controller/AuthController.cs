using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.Controller;

/// <summary>
/// Controller xử lý các endpoint xác thực.
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthBL authBL) : ControllerBase
{
    /// <summary>
    /// Đăng nhập SSO thông qua ticket do core-service cấp.
    /// </summary>
    [HttpPost("sso")]
    public async Task<IActionResult> Sso([FromBody] SsoRequest body, CancellationToken ct)
    {
        // Gọi BL để kiểm tra ticket và phát hành JWT.
        var (ok, error, payload) = await authBL.SsoLogin(body.Ticket, ct);
        if (!ok)
        {
            // Phân tách mã lỗi để trả đúng HTTP status.
            if (error == "ticket required") return BadRequest(new { error });
            return error == "cannot reach core service"
                ? StatusCode(StatusCodes.Status502BadGateway, new { error })
                : Unauthorized(new { error });
        }
        return Ok(payload);
    }
}
