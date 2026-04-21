using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.Controller;

/// <summary>
/// Controller phục vụ internal API giữa service AI và social-service.
/// </summary>
[ApiController]
[Route("internal")]
[ServiceFilter(typeof(InternalApiKeyActionFilter))]
public sealed class InternalController(IInternalBL internalBL) : ControllerBase
{
    /// <summary>
    /// Ghi log tin nhắn bot/admin vào hội thoại.
    /// </summary>
    [HttpPost("messages")]
    public async Task<IActionResult> LogMessage([FromBody] LogBotMessageBody body, CancellationToken ct)
    {
        var (ok, error) = await internalBL.LogMessage(body, ct);
        if (!ok) return BadRequest(new { error });
        return StatusCode(StatusCodes.Status201Created);
    }

    /// <summary>
    /// Tạo hoặc cập nhật lead từ dữ liệu AI detect.
    /// </summary>
    [HttpPost("leads")]
    public async Task<IActionResult> CreateLead([FromBody] CreateLeadBody body, CancellationToken ct)
    {
        var (ok, error) = await internalBL.CreateLead(body, ct);
        if (!ok) return BadRequest(new { error });
        return StatusCode(StatusCodes.Status201Created);
    }

    /// <summary>
    /// Gửi tin nhắn text ra Facebook Messenger theo page + PSID.
    /// </summary>
    [HttpPost("facebook/reply")]
    public async Task<IActionResult> SendFacebookReply([FromBody] SendFacebookReplyBody body, CancellationToken ct)
    {
        var (ok, error, payload) = await internalBL.SendFacebookReply(body, ct);
        if (!ok) return BadRequest(new { error });
        return Ok(payload);
    }

    /// <summary>
    /// Cập nhật hồ sơ khách hàng từ AI enrichment.
    /// </summary>
    [HttpPatch("customers")]
    public async Task<IActionResult> UpdateCustomer([FromBody] UpdateCustomerInternalBody body, CancellationToken ct)
    {
        var (ok, error) = await internalBL.UpdateCustomer(body, ct);
        if (!ok) return error == "not found" ? NotFound(new { error = "not found" }) : BadRequest(new { error });
        return Ok(new { id = body.CustomerId });
    }

    /// <summary>
    /// Lấy cấu hình fanpage theo external page id.
    /// </summary>
    [HttpGet("fanpages/config")]
    public async Task<IActionResult> FanpageConfig([FromQuery] string pageId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(pageId)) return BadRequest(new { error = "pageId query param required" });
        var fp = await internalBL.GetFanpageConfig(pageId, ct);
        return fp is null ? NotFound(new { error = "not found" }) : Ok(fp);
    }

    /// <summary>
    /// Lookup hoặc tự tạo customer theo psid/zaloId.
    /// </summary>
    [HttpGet("customers/lookup")]
    public async Task<IActionResult> CustomerLookup([FromQuery] string fanpageId, [FromQuery] string psid, [FromQuery] string zaloId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(fanpageId) || (string.IsNullOrWhiteSpace(psid) && string.IsNullOrWhiteSpace(zaloId)))
        {
            return BadRequest(new { error = "fanpageId and (psid or zaloId) required" });
        }
        var customer = await internalBL.LookupCustomer(fanpageId, psid, zaloId, ct);
        return Ok(customer);
    }
}
