using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using ChatBotPegatron.BL;
using ChatBotPegatron.Infrastructure;
using Npgsql;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho tích hợp webhook/AI service.
/// </summary>
public interface IWebhookDL
{
    bool VerifyHmacSha256(string body, string secret, string signature, string prefix);
    Task<AiProcessResponse?> ForwardToAi(object payload, CancellationToken ct);
    Task<IdCardInfo?> DetectIdCard(string imageUrl, CancellationToken ct);
    Task<FbUserProfile?> GetFacebookUserProfile(string pageAccessToken, string psid, CancellationToken ct);
    Task<(bool ok, string? error, FbSendMessageResponse? payload)> SendFacebookTextMessage(string pageAccessToken, string pageId, string recipientPsid, string text, CancellationToken ct);
    Task EnsureWebhookPayloadStore();
    Task SaveWebhookPayload(string channel, string eventName, string externalPageId, string senderId, string payloadJson, CancellationToken ct);
}

/// <summary>
/// Triển khai tích hợp HTTP cho webhook.
/// </summary>
public sealed class WebhookDL(HttpClient httpClient, AppConfig config, NpgsqlDataSource db, ILogger<WebhookDL> logger) : IWebhookDL
{
    private const string FbGraphBaseUrl = "https://graph.facebook.com";

    public bool VerifyHmacSha256(string body, string secret, string signature, string prefix)
    {
        // Tính lại chữ ký HMAC để so khớp với chữ ký gửi từ platform.
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(body));
        var expected = prefix + Convert.ToHexString(hash).ToLowerInvariant();
        return string.Equals(expected, signature, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<AiProcessResponse?> ForwardToAi(object payload, CancellationToken ct)
    {
        // Gọi AI service xử lý nội dung chat.
        if (string.IsNullOrWhiteSpace(config.AiServiceUrl)) return null;
        var resp = await httpClient.PostAsJsonAsync($"{config.AiServiceUrl}/process", payload, ct);
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadFromJsonAsync<AiProcessResponse>(cancellationToken: ct);
    }

    public async Task<IdCardInfo?> DetectIdCard(string imageUrl, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(config.AiServiceUrl) || string.IsNullOrWhiteSpace(imageUrl)) return null;
        var resp = await httpClient.PostAsJsonAsync($"{config.AiServiceUrl}/analyze/id-card", new { imageUrl, channel = "zalo" }, ct);
        if (!resp.IsSuccessStatusCode) return null;
        var body = await resp.Content.ReadFromJsonAsync<IdCardDetectResponse>(cancellationToken: ct);
        if (body is null || !body.IsIdCard) return null;
        return new IdCardInfo
        {
            FullName = body.FullName ?? "",
            IdCardNumber = body.IdCardNumber ?? "",
            PermanentAddress = body.PermanentAddress ?? "",
            CurrentAddress = body.CurrentAddress ?? "",
            IssueDate = body.IssueDate ?? "",
            DateOfBirth = body.DateOfBirth ?? "",
            Gender = body.Gender ?? "",
            Confidence = body.Confidence,
            Raw = body.Raw ?? new Dictionary<string, object?>()
        };
    }

    public async Task<FbUserProfile?> GetFacebookUserProfile(string pageAccessToken, string psid, CancellationToken ct)
    {
        if (!config.SocialOutboundEnabled)
        {
            return null;
        }
        if (string.IsNullOrWhiteSpace(pageAccessToken) || string.IsNullOrWhiteSpace(psid))
        {
            return null;
        }

        var fields = "id,name,first_name,last_name,profile_pic";
        var url = $"{FbGraphBaseUrl}/v19.0/{Uri.EscapeDataString(psid)}?fields={Uri.EscapeDataString(fields)}&access_token={Uri.EscapeDataString(pageAccessToken)}";

        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            var resp = await httpClient.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var raw = await resp.Content.ReadAsStringAsync(ct);
                return null;
            }

            return await resp.Content.ReadFromJsonAsync<FbUserProfile>(cancellationToken: ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to fetch facebook profile for psid={Psid}", psid);
            return null;
        }
    }

    public async Task<(bool ok, string? error, FbSendMessageResponse? payload)> SendFacebookTextMessage(string pageAccessToken, string pageId, string recipientPsid, string text, CancellationToken ct)
    {
        if (!config.SocialOutboundEnabled)
        {
            return (false, "social outbound disabled", null);
        }
        if (string.IsNullOrWhiteSpace(pageAccessToken))
        {
            return (false, "page access token missing", null);
        }
        if (string.IsNullOrWhiteSpace(pageId))
        {
            return (false, "page id missing", null);
        }
        if (string.IsNullOrWhiteSpace(recipientPsid))
        {
            return (false, "recipient psid required", null);
        }
        if (string.IsNullOrWhiteSpace(text))
        {
            return (false, "text required", null);
        }

        var url = $"{FbGraphBaseUrl}/v25.0/{Uri.EscapeDataString(pageId)}/messages?access_token={Uri.EscapeDataString(pageAccessToken)}";
        var body = new
        {
            recipient = new { id = recipientPsid },
            message = new { text },
            messaging_type = "RESPONSE"
        };

        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(body)
            };

            var resp = await httpClient.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var raw = await resp.Content.ReadAsStringAsync(ct);
                return (false, $"facebook send failed: status={(int)resp.StatusCode}, {ExtractFacebookError(raw)}", null);
            }

            var payload = await resp.Content.ReadFromJsonAsync<FbSendMessageResponse>(cancellationToken: ct);
            return payload is null
                ? (false, "facebook send failed: empty response", null)
                : (true, null, payload);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send facebook message: psid={Psid}", recipientPsid);
            return (false, "facebook send failed: exception", null);
        }
    }

    public async Task EnsureWebhookPayloadStore()
    {
        await using var conn = await db.OpenConnectionAsync();
        await Repo.EnsureWebhookPayloadStore(conn);
    }

    public async Task SaveWebhookPayload(string channel, string eventName, string externalPageId, string senderId, string payloadJson, CancellationToken ct)
    {
        if (!config.WebhookPayloadLoggingEnabled) return;
        try
        {
            await using var conn = await db.OpenConnectionAsync(ct);
            await Repo.SaveWebhookPayload(conn, channel, eventName, externalPageId, senderId, payloadJson);
        }
        catch (Exception ex)
        {
            // Payload logging must never break webhook handling.
            logger.LogWarning(ex, "Failed to persist webhook payload: channel={Channel}, event={EventName}", channel, eventName);
        }
    }

    private static string ExtractFacebookError(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "unknown";
        }

        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("error", out var err))
            {
                var message = err.TryGetProperty("message", out var msg) ? msg.GetString() ?? "unknown" : "unknown";
                var type = err.TryGetProperty("type", out var typeEl) ? typeEl.GetString() ?? "" : "";
                var code = err.TryGetProperty("code", out var codeEl) ? codeEl.ToString() : "";
                var subcode = err.TryGetProperty("error_subcode", out var subcodeEl) ? subcodeEl.ToString() : "";
                var fbtrace = err.TryGetProperty("fbtrace_id", out var traceEl) ? traceEl.GetString() ?? "" : "";
                return $"message={message}; type={type}; code={code}; subcode={subcode}; fbtrace_id={fbtrace}";
            }
        }
        catch
        {
        }

        return raw.Length > 300 ? raw[..300] : raw;
    }
}
