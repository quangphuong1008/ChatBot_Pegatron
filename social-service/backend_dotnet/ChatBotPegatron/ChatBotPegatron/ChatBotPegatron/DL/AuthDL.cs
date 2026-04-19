using System.Net.Http.Json;
using ChatBotPegatron.BL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho xác thực SSO qua core-service.
/// </summary>
public interface IAuthDL
{
    /// <summary>
    /// Gọi API verify ticket từ core-service.
    /// </summary>
    Task<CoreVerifyResponse?> VerifyTicket(string ticket, CancellationToken ct);
}

/// <summary>
/// Triển khai IAuthDL.
/// </summary>
public sealed class AuthDL(HttpClient httpClient, AppConfig config) : IAuthDL
{
    public async Task<CoreVerifyResponse?> VerifyTicket(string ticket, CancellationToken ct)
    {
        // Gửi ticket sang core-service để xác minh.
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{config.CoreApiUrl}/api/auth/sso/verify")
        {
            Content = JsonContent.Create(new { ticket })
        };
        var resp = await httpClient.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode) return null;
        return await resp.Content.ReadFromJsonAsync<CoreVerifyResponse>(cancellationToken: ct);
    }
}
