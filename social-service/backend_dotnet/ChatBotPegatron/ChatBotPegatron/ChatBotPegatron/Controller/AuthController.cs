using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.Controller;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthBL authBL, ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("sso")]
    public async Task<IActionResult> Sso([FromBody] SsoRequest body, CancellationToken ct)
    {
        (bool ok, string? error, object? payload) result;
        try
        {
            result = await authBL.SsoLogin(body.Ticket, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected SSO error.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "sso internal error" });
        }

        var (ok, error, payload) = result;
        if (!ok)
        {
            if (error == "ticket required") return BadRequest(new { error });
            if (error == "token issue failed") return StatusCode(StatusCodes.Status500InternalServerError, new { error });
            return error == "cannot reach core service"
                ? StatusCode(StatusCodes.Status502BadGateway, new { error })
                : Unauthorized(new { error });
        }

        return Ok(payload);
    }
}
