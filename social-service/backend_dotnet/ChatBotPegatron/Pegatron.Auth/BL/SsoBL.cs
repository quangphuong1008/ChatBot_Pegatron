using Pegatron.Auth.DL;
using Pegatron.Auth.Infrastructure;

namespace Pegatron.Auth.BL;

public interface ISsoBL
{
    Task<(bool ok, int status, string? error, object? payload)> IssueTicket(SsoIssueRequest request, CancellationToken ct);
    Task<(bool ok, int status, string? error, object? payload)> VerifyTicket(SsoVerifyRequest request, CancellationToken ct);
    Task<(bool ok, string redirectOrError, int status)> DevStart(string? email, string? name, string? returnTo, CancellationToken ct);
    string RenderHomeHtml();
}

public sealed class SsoBL(ISsoDL ssoDL, AppConfig config) : ISsoBL
{
    public async Task<(bool ok, int status, string? error, object? payload)> IssueTicket(SsoIssueRequest request, CancellationToken ct)
    {
        var email = (request.Email ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            return (false, StatusCodes.Status400BadRequest, "email required", null);
        }

        var name = string.IsNullOrWhiteSpace(request.Name) ? config.DefaultUserName : request.Name.Trim();
        var ttl = request.TtlSeconds > 0 ? request.TtlSeconds : config.SsoTicketTtlSeconds;
        var (ticket, expiresAt, user) = await ssoDL.IssueTicket(email, name, ttl, ct);

        var redirectTo = string.Empty;
        if (!string.IsNullOrWhiteSpace(request.ReturnTo))
        {
            redirectTo = BuildRedirect(request.ReturnTo, ticket);
        }

        return (true, StatusCodes.Status200OK, null, new
        {
            ticket,
            expiresAt,
            user,
            redirectTo
        });
    }

    public async Task<(bool ok, int status, string? error, object? payload)> VerifyTicket(SsoVerifyRequest request, CancellationToken ct)
    {
        var ticket = (request.Ticket ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(ticket))
        {
            return (false, StatusCodes.Status400BadRequest, "ticket required", null);
        }

        var user = await ssoDL.ConsumeTicket(ticket, ct);
        if (user is null)
        {
            return (false, StatusCodes.Status401Unauthorized, "ticket not found", null);
        }

        if (user.Error is not null)
        {
            return (false, StatusCodes.Status401Unauthorized, user.Error, null);
        }

        return (true, StatusCodes.Status200OK, null, new { user = user.User! });
    }

    public async Task<(bool ok, string redirectOrError, int status)> DevStart(string? email, string? name, string? returnTo, CancellationToken ct)
    {
        var resolvedEmail = string.IsNullOrWhiteSpace(email) ? config.DefaultUserEmail : email.Trim();
        var resolvedName = string.IsNullOrWhiteSpace(name) ? config.DefaultUserName : name.Trim();
        var resolvedReturnTo = string.IsNullOrWhiteSpace(returnTo) ? config.DefaultReturnUrl : returnTo.Trim();

        try
        {
            var (ticket, _, _) = await ssoDL.IssueTicket(resolvedEmail, resolvedName, config.SsoTicketTtlSeconds, ct);
            return (true, BuildRedirect(resolvedReturnTo, ticket), StatusCodes.Status302Found);
        }
        catch
        {
            return (false, "cannot issue ticket", StatusCodes.Status500InternalServerError);
        }
    }

    public string RenderHomeHtml()
    {
        return $$"""
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>Core SSO (Dev)</title>
  <style>
    body { font-family: Arial, sans-serif; margin: 32px; max-width: 560px; }
    .card { border: 1px solid #ddd; border-radius: 10px; padding: 18px; }
    input { width: 100%; margin: 6px 0 14px; padding: 8px; box-sizing: border-box; }
    button { padding: 10px 14px; border: 0; border-radius: 8px; cursor: pointer; background: #0f172a; color: #fff; }
    p { color: #555; font-size: 14px; }
  </style>
</head>
<body>
  <h2>Core SSO Dev Login</h2>
  <p>Generate a one-time SSO ticket then redirect to social frontend callback.</p>
  <div class="card">
    <form method="GET" action="/sso/start">
      <label>Email</label>
      <input name="email" value="{{config.DefaultUserEmail}}" />
      <label>Name</label>
      <input name="name" value="{{config.DefaultUserName}}" />
      <label>Return URL</label>
      <input name="return_to" value="{{config.DefaultReturnUrl}}" />
      <button type="submit">Login With SSO Ticket</button>
    </form>
  </div>
</body>
</html>
""";
    }

    private static string BuildRedirect(string returnTo, string ticket)
    {
        if (!Uri.TryCreate(returnTo, UriKind.Absolute, out var parsed))
        {
            return returnTo;
        }

        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(parsed.Query)
            .ToDictionary(k => k.Key, v => v.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        query["ticket"] = ticket;
        return Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString($"{parsed.Scheme}://{parsed.Authority}{parsed.AbsolutePath}", query!);
    }
}
