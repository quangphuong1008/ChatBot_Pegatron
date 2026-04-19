using System.Text.RegularExpressions;
using ChatBotPegatron.DL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.BL;

/// <summary>
/// Nghiệp vụ webhook từ các kênh chat.
/// </summary>
public interface IWebhookBL
{
    Task<(int status, string body)> VerifyFacebook(HttpContext ctx);
    Task<(int status, string body)> VerifyZalo(HttpContext ctx);
    Task<(bool ok, string? error)> HandleFacebookPayload(string payloadJson, string signature, CancellationToken ct);
    Task<(bool ok, string? error)> HandleZaloPayload(ZaloPayload payload, CancellationToken ct);
}

/// <summary>
/// Triển khai nghiệp vụ xử lý webhook Facebook/Zalo.
/// </summary>
public sealed class WebhookBL(
    AppConfig config,
    IWebhookDL webhookDL,
    IFanpageDL fanpageDL,
    ICustomerDL customerDL,
    IConversationDL conversationDL,
    IMessageDL messageDL,
    ICandidateProfileDL candidateProfileDL
) : IWebhookBL
{
    private static readonly Regex VnPhoneRegex = new(@"(?i)(?:\+?84|0)(?:[0-9][\s\.\-]?){8,10}", RegexOptions.Compiled);
    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public Task<(int status, string body)> VerifyFacebook(HttpContext ctx)
    {
        var mode = ctx.Request.Query["hub.mode"].ToString();
        var token = ctx.Request.Query["hub.verify_token"].ToString();
        var challenge = ctx.Request.Query["hub.challenge"].ToString();
        if (mode == "subscribe" && token == config.FacebookVerifyToken)
        {
            return Task.FromResult((StatusCodes.Status200OK, challenge));
        }
        return Task.FromResult((StatusCodes.Status403Forbidden, "invalid verify token"));
    }

    public Task<(int status, string body)> VerifyZalo(HttpContext ctx)
    {
        var token = ctx.Request.Query["verifyToken"].ToString();
        return token == config.ZaloVerifyToken
            ? Task.FromResult((StatusCodes.Status200OK, token))
            : Task.FromResult((StatusCodes.Status403Forbidden, "invalid verify token"));
    }

    public async Task<(bool ok, string? error)> HandleFacebookPayload(string payloadJson, string signature, CancellationToken ct)
    {
        // Verify chữ ký để đảm bảo payload đúng từ Facebook.
        if (!string.IsNullOrWhiteSpace(config.FacebookAppSecret) &&
            !webhookDL.VerifyHmacSha256(payloadJson, config.FacebookAppSecret, signature, "sha256="))
        {
            return (false, "invalid signature");
        }

        FbPayload? payload;
        try
        {
            payload = System.Text.Json.JsonSerializer.Deserialize<FbPayload>(payloadJson, JsonOptions);
        }
        catch
        {
            return (false, "invalid payload");
        }
        if (payload is null) return (false, "invalid payload");
        if (payload.Object != "page") return (true, null);

        // Duyệt từng event message để xử lý đồng nhất qua core flow.
        foreach (var entry in payload.Entry)
        {
            foreach (var ev in entry.Messaging)
            {
                if (ev.Message is null) continue;

                var isPageToUser = ev.Message.IsEcho == true ||
                                   string.Equals(ev.Sender.Id, entry.Id, StringComparison.Ordinal);
                var customerExternalId = isPageToUser ? ev.Recipient.Id : ev.Sender.Id;
                if (string.IsNullOrWhiteSpace(customerExternalId)) continue;

                await webhookDL.SaveWebhookPayload(
                    channel: "messenger",
                    eventName: "message",
                    externalPageId: entry.Id,
                    senderId: customerExternalId,
                    payloadJson: System.Text.Json.JsonSerializer.Serialize(new
                    {
                        role = isPageToUser ? "admin" : "user",
                        messaging = ev
                    }),
                    ct: ct);

                var content = ev.Message.Text ?? "";
                var msgType = "text";
                if (ev.Message.Attachments?.Count > 0)
                {
                    var att = ev.Message.Attachments[0];
                    if (att.Type == "audio") { msgType = "audio"; content = att.Payload?.GetValueOrDefault("url")?.ToString() ?? content; }
                    if (att.Type == "image") { msgType = "image"; content = att.Payload?.GetValueOrDefault("url")?.ToString() ?? content; }
                }
                await HandleIncoming(
                    externalPageId: entry.Id,
                    customerExternalId: customerExternalId,
                    channel: "messenger",
                    msgType: msgType,
                    content: content,
                    role: isPageToUser ? "admin" : "user",
                    forwardToAi: !isPageToUser,
                    ct: ct);
            }
        }

        return (true, null);
    }

    public async Task<(bool ok, string? error)> HandleZaloPayload(ZaloPayload payload, CancellationToken ct)
    {
        // Xử lý cả 2 chiều user/page cho Zalo, miễn là có message.
        var senderId = payload.Sender.Id?.Trim() ?? "";
        var recipientId = payload.Recipient.Id?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(senderId) || string.IsNullOrWhiteSpace(recipientId))
        {
            return (true, null);
        }

        await webhookDL.SaveWebhookPayload(
            channel: "zalo",
            eventName: payload.EventName,
            externalPageId: recipientId,
            senderId: senderId,
            payloadJson: System.Text.Json.JsonSerializer.Serialize(payload),
            ct: ct);

        var content = payload.Message.Text ?? "";
        var msgType = "text";
        if (payload.Message.Attachments?.Count > 0)
        {
            var att = payload.Message.Attachments[0];
            if (att.Type == "image") { msgType = "image"; content = att.Payload?.GetValueOrDefault("url")?.ToString() ?? content; }
            if (att.Type == "audio") { msgType = "audio"; content = att.Payload?.GetValueOrDefault("url")?.ToString() ?? content; }
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            return (true, null);
        }

        // Zalo không đảm bảo chiều cố định, nên resolve pageId bằng DB:
        // ưu tiên recipient là page, nếu không có thì sender là page.
        var pageAsRecipient = await fanpageDL.GetByPageId(recipientId, ct);
        var pageAsSender = pageAsRecipient is null ? await fanpageDL.GetByPageId(senderId, ct) : null;

        if (pageAsRecipient is not null)
        {
            await HandleIncoming(
                externalPageId: recipientId,
                customerExternalId: senderId,
                channel: "zalo",
                msgType: msgType,
                content: content,
                role: "user",
                forwardToAi: true,
                ct: ct);
            return (true, null);
        }

        if (pageAsSender is not null)
        {
            await HandleIncoming(
                externalPageId: senderId,
                customerExternalId: recipientId,
                channel: "zalo",
                msgType: msgType,
                content: content,
                role: "admin",
                forwardToAi: false,
                ct: ct);
        }

        return (true, null);
    }

    private async Task HandleIncoming(
        string externalPageId,
        string customerExternalId,
        string channel,
        string msgType,
        string content,
        string role,
        bool forwardToAi,
        CancellationToken ct)
    {
        // Resolve externalPageId -> fanpage nội bộ.
        var fanpage = await fanpageDL.GetByPageId(externalPageId, ct);
        if (fanpage is null) return;

        // Upsert customer + candidate profile + conversation.
        var customer = await customerDL.Upsert(fanpage.Id, customerExternalId, channel, ct);
        await candidateProfileDL.Ensure(customer.Id, fanpage.Id, channel, customerExternalId, customer.Name, ct);

        var conv = await conversationDL.Upsert(customer.Id, fanpage.Id, channel, ct);
        var mediaUrl = msgType is "image" or "audio" ? content : "";
        await messageDL.Insert(conv.Id, role, msgType, content, mediaUrl, ct);

        if (role == "user" && msgType == "text")
        {
            // Trích xuất số điện thoại từ tin nhắn text.
            var phone = ExtractPhoneNumber(content);
            if (!string.IsNullOrWhiteSpace(phone))
            {
                await customerDL.UpdatePhoneOnlyWhenEmpty(customer.Id, phone, ct);
                await candidateProfileDL.UpdatePhone(customer.Id, phone, ct);
            }
        }

        if (role == "user" && channel == "zalo" && msgType == "image")
        {
            // Với ảnh Zalo: thử detect CCCD qua AI service.
            var idCard = await webhookDL.DetectIdCard(content, ct);
            if (idCard is not null)
            {
                await candidateProfileDL.UpdateIdCard(customer.Id, content, idCard, ct);
            }
        }

        if (!forwardToAi) return;

        try
        {
            // Forward dữ liệu sang AI service để sinh phản hồi tự động.
            await webhookDL.ForwardToAi(new
            {
                conversationId = conv.Id,
                customerId = customer.Id,
                customerName = customer.Name,
                fanpageId = fanpage.Id,
                externalPageId,
                channel,
                senderId = channel == "zalo" ? customer.ZaloId : customer.Psid,
                messageType = msgType,
                content,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            }, ct);
        }
        catch
        {
        }
    }

    private static string ExtractPhoneNumber(string text)
    {
        // Chuẩn hóa về định dạng nội địa (0xxxxxxxxx) trước khi lưu.
        var m = VnPhoneRegex.Match(text);
        if (!m.Success) return "";
        var digits = new string(m.Value.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("0084", StringComparison.Ordinal)) digits = "0" + digits[4..];
        else if (digits.StartsWith("84", StringComparison.Ordinal)) digits = "0" + digits[2..];
        return digits.Length is >= 10 and <= 11 ? digits : "";
    }
}
