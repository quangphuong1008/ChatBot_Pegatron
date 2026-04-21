using Npgsql;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho đối tượng conversation.
/// </summary>
public interface IConversationDL
{
    Task<List<Conversation>> List(string fanpageId, string status, int limit, int offset, CancellationToken ct);
    Task<Conversation?> Get(string id, CancellationToken ct);
    Task<Conversation> Upsert(string customerId, string fanpageId, string channel, CancellationToken ct);
    Task SetStatus(string id, string status, bool adminActive, CancellationToken ct);
    Task EnsureSummaryStore(CancellationToken ct);
    Task<ConversationSummaryRecord?> GetSummary(string conversationId, CancellationToken ct);
    Task UpsertSummary(string conversationId, string summaryText, CancellationToken ct);
}

/// <summary>
/// Triển khai truy cập dữ liệu conversation.
/// </summary>
public sealed class ConversationDL(NpgsqlDataSource db) : IConversationDL
{
    public async Task<List<Conversation>> List(string fanpageId, string status, int limit, int offset, CancellationToken ct)
    {
        // Lấy danh sách hội thoại có phân trang.
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.ListConversations(conn, fanpageId, status, limit, offset);
    }

    public async Task<Conversation?> Get(string id, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetConversation(conn, id);
    }

    public async Task<Conversation> Upsert(string customerId, string fanpageId, string channel, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.UpsertConversation(conn, customerId, fanpageId, channel);
    }

    public async Task SetStatus(string id, string status, bool adminActive, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.SetConversationStatus(conn, id, status, adminActive);
    }

    public async Task EnsureSummaryStore(CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.EnsureConversationSummaryStore(conn);
    }

    public async Task<ConversationSummaryRecord?> GetSummary(string conversationId, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetConversationSummary(conn, conversationId);
    }

    public async Task UpsertSummary(string conversationId, string summaryText, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpsertConversationSummary(conn, conversationId, summaryText);
    }
}
