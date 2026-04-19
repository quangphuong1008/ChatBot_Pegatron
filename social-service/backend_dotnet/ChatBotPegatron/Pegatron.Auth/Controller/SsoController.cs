using Microsoft.AspNetCore.Mvc;
using Pegatron.Auth.BL;

namespace Pegatron.Auth.Controller;

[ApiController]
[Route("api/auth/sso")]
public sealed class SsoController(ISsoBL ssoBL) : ControllerBase
{
    [HttpPost("issue")]
    public async Task<IActionResult> Issue([FromBody] SsoIssueRequest body, CancellationToken ct)
    {
        var (ok, status, error, payload) = await ssoBL.IssueTicket(body, ct);
        if (!ok)
        {
            return StatusCode(status, new { error });
        }

        return Ok(payload);
    }

    [HttpPost("verify")]
    public async Task<IActionResult> Verify([FromBody] SsoVerifyRequest body, CancellationToken ct)
    {
        var (ok, status, error, payload) = await ssoBL.VerifyTicket(body, ct);
        if (!ok)
        {
            return StatusCode(status, new { error });
        }

        return Ok(payload);
    }
}
