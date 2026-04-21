using ChatBotPegatron.DL;
using ChatBotPegatron.Infrastructure;
using Microsoft.IdentityModel.Tokens;

namespace ChatBotPegatron.BL;

/// <summary>
/// Nghiệp vụ xác thực người dùng.
/// </summary>
public interface IAuthBL
{
    /// <summary>
    /// Xử lý đăng nhập SSO và trả payload token.
    /// </summary>
    Task<(bool ok, string? error, object? payload)> SsoLogin(string ticket, CancellationToken ct);
}

/// <summary>
/// Triển khai nghiệp vụ xác thực.
/// </summary>
public sealed class AuthBL(IAuthDL authDL, AuthService authService, ILogger<AuthBL> logger) : IAuthBL
{
    public async Task<(bool ok, string? error, object? payload)> SsoLogin(string ticket, CancellationToken ct)
    {
        // Kiểm tra dữ liệu đầu vào trước khi gọi core-service.
        if (string.IsNullOrWhiteSpace(ticket))
        {
            return (false, "ticket required", null);
        }

        CoreVerifyResponse? coreResp;
        try
        {
            coreResp = await authDL.VerifyTicket(ticket, ct);
        }
        catch
        {
            return (false, "cannot reach core service", null);
        }

        if (coreResp is null)
        {
            return (false, "unauthorized", null);
        }

        // Phát hành JWT từ thông tin user đã verify.
        var userId = coreResp.User.Id.ToString();
        string token;
        try
        {
            token = authService.IssueToken(userId, coreResp.User.Email, coreResp.User.Name);
        }
        catch (ArgumentException ex)
        {
            logger.LogError(ex, "JWT secret configuration is invalid.");
            return (false, "token issue failed", null);
        }
        catch (SecurityTokenException ex)
        {
            logger.LogError(ex, "Failed to issue JWT token.");
            return (false, "token issue failed", null);
        }
        return (true, null, new
        {
            token,
            user = new { id = userId, email = coreResp.User.Email, name = coreResp.User.Name }
        });
    }
}
