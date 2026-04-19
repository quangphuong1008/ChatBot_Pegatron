using Npgsql;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho đối tượng lead.
/// </summary>
public interface ILeadDL
{
    Task Upsert(string customerId, string fanpageId, string conversationId, string phone, CancellationToken ct);
    Task<List<Lead>> List(string status, string fanpageId, int limit, int offset, CancellationToken ct);
    Task UpdateStatus(string id, string status, string note, CancellationToken ct);
}

/// <summary>
/// Triển khai truy cập dữ liệu lead.
/// </summary>
public sealed class LeadDL(NpgsqlDataSource db) : ILeadDL
{
    public async Task Upsert(string customerId, string fanpageId, string conversationId, string phone, CancellationToken ct)
    {
        // Upsert lead theo customer.
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpsertLead(conn, customerId, fanpageId, conversationId, phone);
    }

    public async Task<List<Lead>> List(string status, string fanpageId, int limit, int offset, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.ListLeads(conn, status, fanpageId, limit, offset);
    }

    public async Task UpdateStatus(string id, string status, string note, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpdateLeadStatus(conn, id, status, note);
    }
}
