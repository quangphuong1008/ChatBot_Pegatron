using Npgsql;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho đối tượng message.
/// </summary>
public interface IMessageDL
{
    Task Insert(string convId, string role, string type, string content, string mediaUrl, CancellationToken ct);
    Task<List<MessageItem>> List(string convId, int limit, int offset, CancellationToken ct);
}

/// <summary>
/// Triển khai truy cập dữ liệu message.
/// </summary>
public sealed class MessageDL(NpgsqlDataSource db) : IMessageDL
{
    public async Task Insert(string convId, string role, string type, string content, string mediaUrl, CancellationToken ct)
    {
        // Ghi nhận tin nhắn vào bảng messages.
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.InsertMessage(conn, convId, role, type, content, mediaUrl);
    }

    public async Task<List<MessageItem>> List(string convId, int limit, int offset, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.ListMessages(conn, convId, limit, offset);
    }
}
