using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.Controller;

/// <summary>
/// Controller quản lý lead.
/// </summary>
[ApiController]
[Route("api/leads")]
[ServiceFilter(typeof(JwtAuthorizeFilter))]
public sealed class LeadsController(ILeadBL leadBL) : ControllerBase
{
    /// <summary>
    /// Lấy danh sách lead.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string status = "", [FromQuery] string fanpageId = "", [FromQuery] int limit = 50, [FromQuery] int offset = 0, CancellationToken ct = default)
        => Ok(await leadBL.List(status, fanpageId, limit, offset, ct));

    /// <summary>
    /// Cập nhật trạng thái lead.
    /// </summary>
    [HttpPatch("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateLeadBody body, CancellationToken ct)
    {
        var (ok, error) = await leadBL.Update(id, body.Status, body.Note ?? "", ct);
        if (!ok) return BadRequest(new { error });
        return Ok(new { id, status = body.Status });
    }
}
