using ChatBotPegatron.DL;

namespace ChatBotPegatron.BL;

/// <summary>
/// Nghiệp vụ internal API.
/// </summary>
public interface IInternalBL
{
    Task<(bool ok, string? error)> LogMessage(LogBotMessageBody body, CancellationToken ct);
    Task<(bool ok, string? error)> CreateLead(CreateLeadBody body, CancellationToken ct);
    Task<(bool ok, string? error)> UpdateCustomer(UpdateCustomerInternalBody body, CancellationToken ct);
    Task<(bool ok, string? error, object? payload)> SendFacebookReply(SendFacebookReplyBody body, CancellationToken ct);
    Task<Fanpage?> GetFanpageConfig(string pageId, CancellationToken ct);
    Task<Customer> LookupCustomer(string fanpageId, string psid, string zaloId, CancellationToken ct);
}

/// <summary>
/// Triển khai nghiệp vụ internal API.
/// </summary>
public sealed class InternalBL(
    IInternalDL internalDL,
    IFanpageDL fanpageDL,
    IWebhookDL webhookDL,
    ICustomerDL customerDL,
    IConversationDL conversationDL,
    IMessageDL messageDL
) : IInternalBL
{
    public async Task<(bool ok, string? error)> LogMessage(LogBotMessageBody body, CancellationToken ct)
    {
        // Validate dữ liệu message từ AI service.
        if (string.IsNullOrWhiteSpace(body.ConversationId) || string.IsNullOrWhiteSpace(body.Content))
        {
            return (false, "conversationId and content required");
        }
        var role = string.IsNullOrWhiteSpace(body.Role) ? "bot" : body.Role;
        var type = string.IsNullOrWhiteSpace(body.Type) ? "text" : body.Type;
        await internalDL.InsertMessage(body.ConversationId, role, type, body.Content, body.MediaUrl ?? "", ct);
        return (true, null);
    }

    public async Task<(bool ok, string? error)> CreateLead(CreateLeadBody body, CancellationToken ct)
    {
        // Dữ liệu customer và phone là bắt buộc để tạo lead.
        if (string.IsNullOrWhiteSpace(body.CustomerId) || string.IsNullOrWhiteSpace(body.Phone))
        {
            return (false, "customerId and phone required");
        }
        await internalDL.UpsertLead(body.CustomerId, body.FanpageId ?? "", body.ConversationId ?? "", body.Phone, ct);
        var c = await internalDL.GetCustomer(body.CustomerId, ct);
        if (c is not null && string.IsNullOrWhiteSpace(c.Phone))
        {
            // Đồng bộ phone về bảng customers nếu trước đó còn trống.
            await internalDL.UpdateCustomer(c.Id, c.Name, body.Phone, c.FunnelStage, c.Notes, c.LeadScore, ct);
        }
        return (true, null);
    }

    public async Task<(bool ok, string? error)> UpdateCustomer(UpdateCustomerInternalBody body, CancellationToken ct)
    {
        // Kiểm tra customer tồn tại trước khi merge cập nhật.
        if (string.IsNullOrWhiteSpace(body.CustomerId)) return (false, "customerId required");
        var c = await internalDL.GetCustomer(body.CustomerId, ct);
        if (c is null) return (false, "not found");
        await internalDL.UpdateCustomer(
            body.CustomerId,
            string.IsNullOrWhiteSpace(body.Name) ? c.Name : body.Name,
            string.IsNullOrWhiteSpace(body.Phone) ? c.Phone : body.Phone,
            string.IsNullOrWhiteSpace(body.FunnelStage) ? c.FunnelStage : body.FunnelStage,
            string.IsNullOrWhiteSpace(body.Notes) ? c.Notes : body.Notes,
            body.LeadScore ?? c.LeadScore,
            ct
        );
        return (true, null);
    }

    public Task<Fanpage?> GetFanpageConfig(string pageId, CancellationToken ct) => internalDL.GetFanpageByPageId(pageId, ct);

    public async Task<(bool ok, string? error, object? payload)> SendFacebookReply(SendFacebookReplyBody body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.ExternalPageId) ||
            string.IsNullOrWhiteSpace(body.RecipientPsid) ||
            string.IsNullOrWhiteSpace(body.Text))
        {
            return (false, "externalPageId, recipientPsid, text required", null);
        }

        var fanpage = await fanpageDL.GetByPageId(body.ExternalPageId, ct);
        if (fanpage is null)
        {
            return (false, "fanpage not found", null);
        }

        var (okSend, sendError, sendPayload) = await webhookDL.SendFacebookTextMessage(
            fanpage.AccessToken,
            fanpage.PageId,
            body.RecipientPsid.Trim(),
            body.Text.Trim(),
            ct);

        if (!okSend)
        {
            return (false, sendError ?? "send failed", null);
        }

        var customer = await customerDL.Upsert(fanpage.Id, body.RecipientPsid.Trim(), "messenger", ct);
        Conversation conv;
        if (!string.IsNullOrWhiteSpace(body.ConversationId))
        {
            var existingConv = await conversationDL.Get(body.ConversationId.Trim(), ct);
            conv = existingConv is not null
                ? existingConv
                : await conversationDL.Upsert(customer.Id, fanpage.Id, "messenger", ct);
        }
        else
        {
            conv = await conversationDL.Upsert(customer.Id, fanpage.Id, "messenger", ct);
        }

        var role = string.IsNullOrWhiteSpace(body.Role) ? "bot" : body.Role.Trim();
        await messageDL.Insert(conv.Id, role, "text", body.Text.Trim(), "", ct);

        return (true, null, new
        {
            conversationId = conv.Id,
            recipientPsid = body.RecipientPsid.Trim(),
            facebook = sendPayload
        });
    }

    public Task<Customer> LookupCustomer(string fanpageId, string psid, string zaloId, CancellationToken ct)
    {
        // Ưu tiên zaloId nếu có, ngược lại dùng psid.
        var channel = string.IsNullOrWhiteSpace(zaloId) ? "messenger" : "zalo";
        var sender = string.IsNullOrWhiteSpace(zaloId) ? psid : zaloId;
        return internalDL.UpsertCustomer(fanpageId, sender, channel, ct);
    }
}
