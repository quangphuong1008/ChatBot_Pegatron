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
    Task ForwardToAi(object payload, CancellationToken ct);
    Task<IdCardInfo?> DetectIdCard(string imageUrl, CancellationToken ct);
    Task EnsureWebhookPayloadStore();
    Task SaveWebhookPayload(string channel, string eventName, string externalPageId, string senderId, string payloadJson, CancellationToken ct);
}

/// <summary>
/// Triển khai tích hợp HTTP cho webhook.
/// </summary>
public sealed class WebhookDL(HttpClient httpClient, AppConfig config, NpgsqlDataSource db) : IWebhookDL
{
    public bool VerifyHmacSha256(string body, string secret, string signature, string prefix)
    {
        // Tính lại chữ ký HMAC để so khớp với chữ ký gửi từ platform.
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(body));
        var expected = prefix + Convert.ToHexString(hash).ToLowerInvariant();
        return string.Equals(expected, signature, StringComparison.OrdinalIgnoreCase);
    }

    public async Task ForwardToAi(object payload, CancellationToken ct)
    {
        // Gọi AI service xử lý nội dung chat.
        if (string.IsNullOrWhiteSpace(config.AiServiceUrl)) return;
        await httpClient.PostAsJsonAsync($"{config.AiServiceUrl}/process", payload, ct);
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

    public async Task EnsureWebhookPayloadStore()
    {
        await using var conn = await db.OpenConnectionAsync();
        await Repo.EnsureWebhookPayloadStore(conn);
    }

    public async Task SaveWebhookPayload(string channel, string eventName, string externalPageId, string senderId, string payloadJson, CancellationToken ct)
    {
        if (!config.WebhookPayloadLoggingEnabled) return;
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.SaveWebhookPayload(conn, channel, eventName, externalPageId, senderId, payloadJson);
    }
}
