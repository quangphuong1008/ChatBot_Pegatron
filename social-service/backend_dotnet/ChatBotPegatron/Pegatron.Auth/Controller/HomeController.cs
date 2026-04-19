using Microsoft.AspNetCore.Mvc;
using Pegatron.Auth.BL;

namespace Pegatron.Auth.Controller;

[ApiController]
[Route("")]
public sealed class HomeController(ISsoBL ssoBL) : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new { status = "ok" });
    }

    [HttpGet("")]
    public IActionResult Home()
    {
        return Content(ssoBL.RenderHomeHtml(), "text/html");
    }

    [HttpGet("sso/start")]
    public async Task<IActionResult> DevStart([FromQuery] string? email, [FromQuery] string? name, [FromQuery(Name = "return_to")] string? returnTo, CancellationToken ct)
    {
        var (ok, redirectOrError, status) = await ssoBL.DevStart(email, name, returnTo, ct);
        if (!ok)
        {
            return StatusCode(status, new { error = redirectOrError });
        }

        return Redirect(redirectOrError);
    }
}
