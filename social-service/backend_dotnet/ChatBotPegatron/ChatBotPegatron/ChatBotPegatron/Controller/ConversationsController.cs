using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.Controller;

/// <summary>
/// Controller quản lý hội thoại và tin nhắn.
/// </summary>
[ApiController]
[Route("api/conversations")]
[ServiceFilter(typeof(JwtAuthorizeFilter))]
public sealed class ConversationsController(IConversationBL conversationBL) : ControllerBase
{
    /// <summary>
    /// Lấy danh sách hội thoại.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string fanpageId = "", [FromQuery] string status = "", [FromQuery] int limit = 50, [FromQuery] int offset = 0, CancellationToken ct = default)
        => Ok(await conversationBL.List(fanpageId, status, limit, offset, ct));

    /// <summary>
    /// Lấy hội thoại theo id.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id, CancellationToken ct)
    {
        var item = await conversationBL.Get(id, ct);
        return item is null ? NotFound(new { error = "not found" }) : Ok(item);
    }

    /// <summary>
    /// Lấy danh sách tin nhắn trong hội thoại.
    /// </summary>
    [HttpGet("{id}/messages")]
    public async Task<IActionResult> Messages(string id, [FromQuery] int limit = 100, [FromQuery] int offset = 0, CancellationToken ct = default)
        => Ok(await conversationBL.ListMessages(id, limit, offset, ct));

    /// <summary>
    /// Thực hiện takeover/release hội thoại.
    /// </summary>
    [HttpPost("{id}/handoff")]
    public async Task<IActionResult> Handoff(string id, [FromBody] HandoffBody body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.Action)) return BadRequest(new { error = "action required: takeover | release" });
        var (ok, error, payload) = await conversationBL.Handoff(id, body.Action, ct);
        if (!ok) return error == "not found" ? NotFound(new { error = "not found" }) : BadRequest(new { error });
        return Ok(payload);
    }

    /// <summary>
    /// Đóng hội thoại và kích hoạt chấm điểm bot.
    /// </summary>
    [HttpPost("{id}/close")]
    public async Task<IActionResult> Close(string id, CancellationToken ct)
    {
        var (ok, error, payload) = await conversationBL.Close(id, ct);
        if (!ok) return NotFound(new { error = "not found" });
        return Ok(payload);
    }
}
