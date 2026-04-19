using ChatBotPegatron.DL;

namespace ChatBotPegatron.BL;

/// <summary>
/// Nghiệp vụ lead.
/// </summary>
public interface ILeadBL
{
    Task<List<Lead>> List(string status, string fanpageId, int limit, int offset, CancellationToken ct);
    Task<(bool ok, string? error)> Update(string id, string status, string note, CancellationToken ct);
    Task UpsertFromDetectedPhone(string customerId, string fanpageId, string conversationId, string phone, CancellationToken ct);
}

/// <summary>
/// Triển khai nghiệp vụ lead.
/// </summary>
public sealed class LeadBL(ILeadDL leadDL) : ILeadBL
{
    public Task<List<Lead>> List(string status, string fanpageId, int limit, int offset, CancellationToken ct) =>
        leadDL.List(status, fanpageId, limit, offset, ct);

    public async Task<(bool ok, string? error)> Update(string id, string status, string note, CancellationToken ct)
    {
        // Trạng thái là bắt buộc để đảm bảo dữ liệu hợp lệ.
        if (string.IsNullOrWhiteSpace(status)) return (false, "status required");
        await leadDL.UpdateStatus(id, status, note, ct);
        return (true, null);
    }

    public Task UpsertFromDetectedPhone(string customerId, string fanpageId, string conversationId, string phone, CancellationToken ct) =>
        leadDL.Upsert(customerId, fanpageId, conversationId, phone, ct);
}
