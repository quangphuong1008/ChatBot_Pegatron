namespace Pegatron.Auth.Infrastructure;

public sealed class AppConfig
{
    public string Port { get; init; } = "2203";
    public string PostgresDsn { get; init; } = "Host=160.30.137.35;Port=5433;Database=social_service;Username=nmquang;Password=12345678@Abc";
    public string CorsOrigins { get; init; } = "http://localhost:5400,http://localhost:9100";
    public string DefaultReturnUrl { get; init; } = "http://localhost:5400/auth/callback";
    public string DefaultUserEmail { get; init; } = "admin@local.dev";
    public string DefaultUserName { get; init; } = "Local Admin";
    public int SsoTicketTtlSeconds { get; init; } = 180;
}
