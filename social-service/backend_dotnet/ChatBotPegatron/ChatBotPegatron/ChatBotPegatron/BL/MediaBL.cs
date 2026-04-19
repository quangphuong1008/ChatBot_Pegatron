using ChatBotPegatron.DL;

namespace ChatBotPegatron.BL;

/// <summary>
/// Nghiệp vụ media library.
/// </summary>
public interface IMediaBL
{
    Task<List<MediaItem>> List(string fanpageId, string category, CancellationToken ct);
    Task<MediaItem?> Get(string id, CancellationToken ct);
    Task<(bool ok, string? error, MediaItem? data)> Create(MediaItem item, CancellationToken ct);
    Task<(bool ok, string? error)> Update(string id, UpdateMediaBody body, CancellationToken ct);
    Task Delete(string id, CancellationToken ct);
}

/// <summary>
/// Triển khai nghiệp vụ media library.
/// </summary>
public sealed class MediaBL(IMediaDL mediaDL) : IMediaBL
{
    public Task<List<MediaItem>> List(string fanpageId, string category, CancellationToken ct) => mediaDL.List(fanpageId, category, ct);
    public Task<MediaItem?> Get(string id, CancellationToken ct) => mediaDL.Get(id, ct);

    public async Task<(bool ok, string? error, MediaItem? data)> Create(MediaItem item, CancellationToken ct)
    {
        // Validate các trường bắt buộc trước khi tạo media.
        if (string.IsNullOrWhiteSpace(item.Name) || string.IsNullOrWhiteSpace(item.Category) || string.IsNullOrWhiteSpace(item.Url))
        {
            return (false, "name, category, url required", null);
        }
        return (true, null, await mediaDL.Create(item, ct));
    }

    public async Task<(bool ok, string? error)> Update(string id, UpdateMediaBody body, CancellationToken ct)
    {
        // Lấy bản ghi cũ để merge field không gửi lên.
        var existing = await mediaDL.Get(id, ct);
        if (existing is null) return (false, "not found");
        await mediaDL.Update(
            id,
            string.IsNullOrWhiteSpace(body.Name) ? existing.Name : body.Name,
            string.IsNullOrWhiteSpace(body.Category) ? existing.Category : body.Category,
            string.IsNullOrWhiteSpace(body.Url) ? existing.Url : body.Url,
            string.IsNullOrWhiteSpace(body.MimeType) ? existing.MimeType : body.MimeType,
            body.Tags ?? existing.Tags,
            ct
        );
        return (true, null);
    }

    public Task Delete(string id, CancellationToken ct) => mediaDL.Delete(id, ct);
}
