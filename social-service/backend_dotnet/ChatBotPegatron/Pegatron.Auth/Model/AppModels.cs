namespace Pegatron.Auth.Model;

public sealed class SsoIssueRequest
{
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public int TtlSeconds { get; set; }
    public string ReturnTo { get; set; } = "";
}

public sealed class SsoVerifyRequest
{
    public string Ticket { get; set; } = "";
}

public sealed class CoreUser
{
    public long Id { get; set; }
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
}

public sealed class ConsumeTicketResult
{
    public string? Error { get; set; }
    public CoreUser? User { get; set; }
}

public sealed class TicketRow
{
    public long Id { get; set; }
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }

    public CoreUser User => new()
    {
        Id = Id,
        Email = Email,
        Name = Name
    };
}
