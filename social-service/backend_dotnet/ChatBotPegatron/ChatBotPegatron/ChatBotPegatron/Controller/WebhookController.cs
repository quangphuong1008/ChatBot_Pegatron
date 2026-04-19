using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.Controller;

/// <summary>
/// Controller nhận webhook từ Facebook và Zalo.
/// </summary>
[ApiController]
[Route("webhook")]
public sealed class WebhookController(IWebhookBL webhookBL) : ControllerBase
{
    /// <summary>
    /// Endpoint xác thực webhook Facebook.
    /// </summary>
    [HttpGet("facebook")]
    public async Task<IActionResult> FacebookVerify()
    {
        // BL trả về cặp (status, body) để controller quyết định kiểu response.
        var (status, body) = await webhookBL.VerifyFacebook(HttpContext);
        return status == StatusCodes.Status200OK ? Content(body) : StatusCode(status, new { error = body });
    }

    /// <summary>
    /// Endpoint nhận sự kiện Facebook.
    /// </summary>
    [HttpPost("facebook")]
    public async Task<IActionResult> FacebookEvents(CancellationToken ct)
    {
        // Đọc raw body để giữ nguyên payload cho bước verify signature.
        using var reader = new StreamReader(Request.Body);
        var payloadJson = await reader.ReadToEndAsync(ct);
        var sig = Request.Headers["X-Hub-Signature-256"].ToString();
        var (ok, error) = await webhookBL.HandleFacebookPayload(payloadJson, sig, ct);
        if (!ok)
        {
            return error == "invalid signature" ? Unauthorized(new { error }) : BadRequest(new { error });
        }
        return Ok();
    }

    /// <summary>
    /// Endpoint xác thực webhook Zalo.
    /// </summary>
    [HttpGet("zalo")]
    public async Task<IActionResult> ZaloVerify()
    {
        var (status, body) = await webhookBL.VerifyZalo(HttpContext);
        return status == StatusCodes.Status200OK ? Content(body) : StatusCode(status, new { error = body });
    }

    /// <summary>
    /// Endpoint nhận sự kiện Zalo.
    /// </summary>
    [HttpPost("zalo")]
    public async Task<IActionResult> ZaloEvents([FromBody] ZaloPayload payload, CancellationToken ct)
    {
        // Chuyển payload typed sang BL để xử lý nghiệp vụ.
        var (ok, error) = await webhookBL.HandleZaloPayload(payload, ct);
        if (!ok) return BadRequest(new { error });
        return Ok();
    }
}
