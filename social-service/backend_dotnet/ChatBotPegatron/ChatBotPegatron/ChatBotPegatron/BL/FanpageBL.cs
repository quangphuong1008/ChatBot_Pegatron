using ChatBotPegatron.DL;

namespace ChatBotPegatron.BL;

/// <summary>
/// Nghiệp vụ fanpage.
/// </summary>
public interface IFanpageBL
{
    Task<List<Fanpage>> List(CancellationToken ct);
    Task<Fanpage?> Get(string id, CancellationToken ct);
    Task<(bool ok, string? error, Fanpage? data)> Create(Fanpage fanpage, CancellationToken ct);
    Task<(bool ok, string? error, Fanpage? data)> Update(string id, Fanpage fanpage, CancellationToken ct);
    Task Delete(string id, CancellationToken ct);
}

/// <summary>
/// Triển khai nghiệp vụ fanpage.
/// </summary>
public sealed class FanpageBL(IFanpageDL fanpageDL) : IFanpageBL
{
    public Task<List<Fanpage>> List(CancellationToken ct) => fanpageDL.List(ct);
    public Task<Fanpage?> Get(string id, CancellationToken ct) => fanpageDL.Get(id, ct);

    public async Task<(bool ok, string? error, Fanpage? data)> Create(Fanpage fanpage, CancellationToken ct)
    {
        // Bắt buộc đủ thông tin tối thiểu trước khi insert.
        if (string.IsNullOrWhiteSpace(fanpage.Name) || string.IsNullOrWhiteSpace(fanpage.Channel) || string.IsNullOrWhiteSpace(fanpage.PageId))
        {
            return (false, "name, channel, pageId required", null);
        }
        var created = await fanpageDL.Create(fanpage, ct);
        return (true, null, created);
    }

    public async Task<(bool ok, string? error, Fanpage? data)> Update(string id, Fanpage fanpage, CancellationToken ct)
    {
        // Đọc dữ liệu cũ để merge những field không gửi lên.
        var existing = await fanpageDL.Get(id, ct);
        if (existing is null) return (false, "not found", null);
        fanpage.Id = id;
        if (string.IsNullOrWhiteSpace(fanpage.Name)) fanpage.Name = existing.Name;
        if (fanpage.HandoffMinutes == 0) fanpage.HandoffMinutes = existing.HandoffMinutes;
        await fanpageDL.Update(fanpage, ct);
        return (true, null, fanpage);
    }

    public Task Delete(string id, CancellationToken ct) => fanpageDL.Delete(id, ct);
}
