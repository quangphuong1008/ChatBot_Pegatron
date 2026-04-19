using Dapper;
using Npgsql;
using Pegatron.Auth.Infrastructure;

namespace Pegatron.Auth.DL;

public interface ISsoDL
{
    Task RunMigrationsAndSeed();
    Task<(string ticket, DateTime expiresAt, CoreUser user)> IssueTicket(string email, string name, int ttlSeconds, CancellationToken ct);
    Task<ConsumeTicketResult?> ConsumeTicket(string ticket, CancellationToken ct);
}

public sealed class SsoDL(NpgsqlDataSource dataSource, AppConfig config) : ISsoDL
{
    public async Task RunMigrationsAndSeed()
    {
        var migrationPath = Path.Combine(AppContext.BaseDirectory, "migrations", "001_core_sso.sql");
        var sql = await File.ReadAllTextAsync(migrationPath);

        await using var conn = await dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await Repo.RunMigration(conn, tx, sql);
        await Repo.UpsertDefaultUser(conn, tx, config.DefaultUserEmail.Trim(), config.DefaultUserName.Trim());

        await tx.CommitAsync();
    }

    public async Task<(string ticket, DateTime expiresAt, CoreUser user)> IssueTicket(string email, string name, int ttlSeconds, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var user = await Repo.UpsertAndGetUser(conn, tx, email, name);
        var expiresAt = DateTime.UtcNow.AddSeconds(ttlSeconds);
        var ticket = Convert.ToHexString(Guid.NewGuid().ToByteArray()) + Convert.ToHexString(Guid.NewGuid().ToByteArray());

        await Repo.InsertTicket(conn, tx, ticket, user.Id, expiresAt);
        await tx.CommitAsync(ct);

        return (ticket.ToLowerInvariant(), expiresAt, user);
    }

    public async Task<ConsumeTicketResult?> ConsumeTicket(string ticket, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var row = await Repo.GetTicketForUpdate(conn, tx, ticket);
        if (row is null)
        {
            return null;
        }

        if (row.UsedAt.HasValue)
        {
            return new ConsumeTicketResult { Error = "ticket used" };
        }

        if (DateTime.UtcNow > row.ExpiresAt)
        {
            return new ConsumeTicketResult { Error = "ticket expired" };
        }

        await Repo.MarkTicketUsed(conn, tx, ticket);
        await tx.CommitAsync(ct);

        return new ConsumeTicketResult { User = row.User };
    }
}
