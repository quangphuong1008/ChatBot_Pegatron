using Npgsql;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho internal API.
/// </summary>
public interface IInternalDL
{
    Task InsertMessage(string conversationId, string role, string type, string content, string mediaUrl, CancellationToken ct);
    Task UpsertLead(string customerId, string fanpageId, string conversationId, string phone, CancellationToken ct);
    Task<Customer?> GetCustomer(string customerId, CancellationToken ct);
    Task UpdateCustomer(string id, string name, string phone, string stage, string notes, int leadScore, CancellationToken ct);
    Task<Fanpage?> GetFanpageByPageId(string pageId, CancellationToken ct);
    Task<Customer> UpsertCustomer(string fanpageId, string senderId, string channel, CancellationToken ct);
}

/// <summary>
/// Triển khai truy cập dữ liệu cho internal API.
/// </summary>
public sealed class InternalDL(NpgsqlDataSource db) : IInternalDL
{
    public async Task InsertMessage(string conversationId, string role, string type, string content, string mediaUrl, CancellationToken ct)
    {
        // Ghi tin nhắn do AI/Admin gửi vào hệ thống.
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.InsertMessage(conn, conversationId, role, type, content, mediaUrl);
    }

    public async Task UpsertLead(string customerId, string fanpageId, string conversationId, string phone, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpsertLead(conn, customerId, fanpageId, conversationId, phone);
    }

    public async Task<Customer?> GetCustomer(string customerId, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetCustomer(conn, customerId);
    }

    public async Task UpdateCustomer(string id, string name, string phone, string stage, string notes, int leadScore, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpdateCustomer(conn, id, name, phone, stage, notes, leadScore);
    }

    public async Task<Fanpage?> GetFanpageByPageId(string pageId, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetFanpageByPageId(conn, pageId);
    }

    public async Task<Customer> UpsertCustomer(string fanpageId, string senderId, string channel, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.UpsertCustomer(conn, fanpageId, senderId, channel);
    }
}
