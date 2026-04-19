using Dapper;
using Npgsql;

namespace Pegatron.Auth.DL;

public static class Repo
{
    public static async Task RunMigration(NpgsqlConnection conn, NpgsqlTransaction tx, string script)
    {
        var statements = script.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var stmt in statements)
        {
            if (string.IsNullOrWhiteSpace(stmt)) continue;
            await conn.ExecuteAsync(new CommandDefinition(stmt, transaction: tx));
        }
    }

    public static Task UpsertDefaultUser(NpgsqlConnection conn, NpgsqlTransaction tx, string email, string name)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return Task.CompletedTask;
        }

        return conn.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO core_users (email, name, created_at, updated_at)
            VALUES (@email, @name, @now, @now)
            ON CONFLICT (email) DO UPDATE SET name = EXCLUDED.name, updated_at = EXCLUDED.updated_at
            """,
            new { email, name = string.IsNullOrWhiteSpace(name) ? "Local Admin" : name, now = DateTime.UtcNow },
            tx));
    }

    public static async Task<CoreUser> UpsertAndGetUser(NpgsqlConnection conn, NpgsqlTransaction tx, string email, string name)
    {
        await conn.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO core_users (email, name, created_at, updated_at)
            VALUES (@email, @name, @now, @now)
            ON CONFLICT (email) DO UPDATE SET name = EXCLUDED.name, updated_at = EXCLUDED.updated_at
            """,
            new { email, name, now = DateTime.UtcNow },
            tx));

        var user = await conn.QueryFirstAsync<CoreUser>(new CommandDefinition(
            "SELECT id, email, name FROM core_users WHERE email = @email",
            new { email },
            tx));

        return user;
    }

    public static Task InsertTicket(NpgsqlConnection conn, NpgsqlTransaction tx, string ticket, long userId, DateTime expiresAt)
    {
        return conn.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO core_sso_tickets (ticket, user_id, expires_at, used_at, created_at)
            VALUES (@ticket, @userId, @expiresAt, NULL, @now)
            """,
            new { ticket = ticket.ToLowerInvariant(), userId, expiresAt, now = DateTime.UtcNow },
            tx));
    }

    public static Task<TicketRow?> GetTicketForUpdate(NpgsqlConnection conn, NpgsqlTransaction tx, string ticket)
    {
        return conn.QueryFirstOrDefaultAsync<TicketRow>(new CommandDefinition(
            """
            SELECT u.id, u.email, u.name, t.expires_at AS expiresAt, t.used_at AS usedAt
            FROM core_sso_tickets t
            JOIN core_users u ON u.id = t.user_id
            WHERE t.ticket = @ticket
            FOR UPDATE
            """,
            new { ticket },
            tx));
    }

    public static Task MarkTicketUsed(NpgsqlConnection conn, NpgsqlTransaction tx, string ticket)
    {
        return conn.ExecuteAsync(new CommandDefinition(
            "UPDATE core_sso_tickets SET used_at = @now WHERE ticket = @ticket",
            new { now = DateTime.UtcNow, ticket },
            tx));
    }
}
