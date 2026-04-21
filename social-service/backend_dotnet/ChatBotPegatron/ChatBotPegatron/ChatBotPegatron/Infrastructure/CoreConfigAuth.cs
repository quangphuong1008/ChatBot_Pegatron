using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ChatBotPegatron.Infrastructure;

/// <summary>
/// Cấu hình runtime của social-service đọc từ appsettings.
/// </summary>
public sealed class AppConfig
{
    public string Port { get; init; } = "1008";
    public string PostgresDsn { get; init; } = "Host=160.30.137.35;Port=5433;Database=social_service;Username=nmquang;Password=12345678@Abc";
    public string JwtSecret { get; init; } = "social-dev-secret";
    public string CoreApiUrl { get; init; } = "http://localhost:2203";
    public string CorsOrigins { get; init; } = "http://localhost:5400";
    public string FacebookAppSecret { get; init; } = "";
    public string FacebookVerifyToken { get; init; } = "my-verify-token";
    public string ZaloAppSecret { get; init; } = "";
    public string ZaloVerifyToken { get; init; } = "my-zalo-verify-token";
    public bool SocialOutboundEnabled { get; init; } = true;
    public string AiServiceUrl { get; init; } = "http://localhost:8200";
    public bool AiContextFromBackend { get; init; } = true;
    public string InternalApiKey { get; init; } = "";
    public bool WebhookPayloadLoggingEnabled { get; init; } = false;
}

/// <summary>
/// Service xử lý phát hành và kiểm tra JWT.
/// </summary>
public sealed class AuthService(string secret)
{
    public AuthService(AppConfig cfg) : this(cfg.JwtSecret) { }
    private readonly byte[] _key = Encoding.UTF8.GetBytes(secret);
    public string IssueToken(string userId, string email, string name)
    {
        // Tạo claim chuẩn để frontend dùng cho auth context.
        var claims = new[]
        {
            new Claim("userId", userId),
            new Claim("email", email),
            new Claim("name", name),
            new Claim(JwtRegisteredClaimNames.Sub, "access"),
            new Claim(JwtRegisteredClaimNames.Iss, "social-service"),
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };
        var creds = new Microsoft.IdentityModel.Tokens.SigningCredentials(
            new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(_key),
            Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256
        );
        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(24),
            signingCredentials: creds
        );
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    public bool Validate(string token)
    {
        try
        {
            // Validate chữ ký + hạn token.
            new JwtSecurityTokenHandler().ValidateToken(token, new Microsoft.IdentityModel.Tokens.TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(_key),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            }, out _);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

