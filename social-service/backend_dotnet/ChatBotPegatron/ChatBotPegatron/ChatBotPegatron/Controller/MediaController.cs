using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.Controller;

/// <summary>
/// Controller quản lý thư viện media.
/// </summary>
[ApiController]
[Route("api/media")]
[ServiceFilter(typeof(JwtAuthorizeFilter))]
public sealed class MediaController(IMediaBL mediaBL) : ControllerBase
{
    /// <summary>
    /// Lấy danh sách media.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string fanpageId = "", [FromQuery] string category = "", CancellationToken ct = default)
        => Ok(await mediaBL.List(fanpageId, category, ct));

    /// <summary>
    /// Lấy chi tiết media.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id, CancellationToken ct)
    {
        var item = await mediaBL.Get(id, ct);
        return item is null ? NotFound(new { error = "not found" }) : Ok(item);
    }

    /// <summary>
    /// Tạo media mới.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MediaItem body, CancellationToken ct)
    {
        var (ok, error, data) = await mediaBL.Create(body, ct);
        return ok ? StatusCode(StatusCodes.Status201Created, data) : BadRequest(new { error });
    }

    /// <summary>
    /// Cập nhật media.
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateMediaBody body, CancellationToken ct)
    {
        var (ok, error) = await mediaBL.Update(id, body, ct);
        if (!ok) return error == "not found" ? NotFound(new { error = "not found" }) : BadRequest(new { error });
        return Ok(new { id });
    }

    /// <summary>
    /// Xóa media.
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        await mediaBL.Delete(id, ct);
        return NoContent();
    }
}
