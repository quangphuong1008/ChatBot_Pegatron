using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.Controller;

/// <summary>
/// Controller quản lý fanpage.
/// </summary>
[ApiController]
[Route("api/fanpages")]
[ServiceFilter(typeof(JwtAuthorizeFilter))]
public sealed class FanpagesController(IFanpageBL fanpageBL) : ControllerBase
{
    /// <summary>
    /// Lấy danh sách fanpage.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await fanpageBL.List(ct));

    /// <summary>
    /// Lấy chi tiết fanpage theo id.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id, CancellationToken ct)
    {
        var item = await fanpageBL.Get(id, ct);
        return item is null ? NotFound(new { error = "not found" }) : Ok(item);
    }

    /// <summary>
    /// Tạo mới fanpage.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Fanpage body, CancellationToken ct)
    {
        // Validate business rule trong BL.
        var (ok, error, data) = await fanpageBL.Create(body, ct);
        return ok ? StatusCode(StatusCodes.Status201Created, data) : BadRequest(new { error });
    }

    /// <summary>
    /// Cập nhật fanpage.
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] Fanpage body, CancellationToken ct)
    {
        var (ok, error, data) = await fanpageBL.Update(id, body, ct);
        if (!ok) return error == "not found" ? NotFound(new { error = "not found" }) : BadRequest(new { error });
        return Ok(data);
    }

    /// <summary>
    /// Xóa fanpage theo id.
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        await fanpageBL.Delete(id, ct);
        return NoContent();
    }
}
