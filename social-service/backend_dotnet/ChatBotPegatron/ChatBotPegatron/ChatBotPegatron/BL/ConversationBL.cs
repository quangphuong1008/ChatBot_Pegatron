using ChatBotPegatron.DL;

namespace ChatBotPegatron.BL;

/// <summary>
/// Nghiệp vụ hội thoại.
/// </summary>
public interface IConversationBL
{
    Task<List<Conversation>> List(string fanpageId, string status, int limit, int offset, CancellationToken ct);
    Task<Conversation?> Get(string id, CancellationToken ct);
    Task<List<MessageItem>> ListMessages(string id, int limit, int offset, CancellationToken ct);
    Task<(bool ok, string? error, object? payload)> Handoff(string id, string action, CancellationToken ct);
    Task<(bool ok, string? error, object? payload)> Close(string id, CancellationToken ct);
}

/// <summary>
/// Triển khai nghiệp vụ hội thoại.
/// </summary>
public sealed class ConversationBL(IConversationDL conversationDL, IMessageDL messageDL, QualityAnalyzer analyzer) : IConversationBL
{
    public Task<List<Conversation>> List(string fanpageId, string status, int limit, int offset, CancellationToken ct) =>
        conversationDL.List(fanpageId, status, limit, offset, ct);

    public Task<Conversation?> Get(string id, CancellationToken ct) => conversationDL.Get(id, ct);

    public Task<List<MessageItem>> ListMessages(string id, int limit, int offset, CancellationToken ct) =>
        messageDL.List(id, limit, offset, ct);

    public async Task<(bool ok, string? error, object? payload)> Handoff(string id, string action, CancellationToken ct)
    {
        // Kiểm tra hội thoại có tồn tại không.
        var conv = await conversationDL.Get(id, ct);
        if (conv is null) return (false, "not found", null);

        // Cập nhật trạng thái takeover/release.
        if (action == "takeover") await conversationDL.SetStatus(id, "admin", true, ct);
        else if (action == "release") await conversationDL.SetStatus(id, "active", false, ct);
        else return (false, "unknown action", null);
        return (true, null, new { status = "ok", action });
    }

    public async Task<(bool ok, string? error, object? payload)> Close(string id, CancellationToken ct)
    {
        // Đóng hội thoại và trigger chấm điểm bot chạy nền.
        var conv = await conversationDL.Get(id, ct);
        if (conv is null) return (false, "not found", null);
        if (conv.Status == "closed") return (true, null, new { status = "ok", note = "already closed" });
        await conversationDL.SetStatus(id, "closed", false, ct);
        _ = Task.Run(() => analyzer.ScoreConversation(id, conv.FanpageId), ct);
        return (true, null, new { status = "ok" });
    }
}
