using ChatBotPegatron.DL;
using ChatBotPegatron.Infrastructure;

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
public sealed class AuthBL(IAuthDL authDL, AuthService authService) : IAuthBL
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
        var token = authService.IssueToken(userId, coreResp.User.Email, coreResp.User.Name);
        return (true, null, new
        {
            token,
            user = new { id = userId, email = coreResp.User.Email, name = coreResp.User.Name }
        });
    }
}
