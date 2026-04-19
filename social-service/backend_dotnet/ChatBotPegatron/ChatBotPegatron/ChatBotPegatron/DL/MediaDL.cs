using Npgsql;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho media library.
/// </summary>
public interface IMediaDL
{
    Task<List<MediaItem>> List(string fanpageId, string category, CancellationToken ct);
    Task<MediaItem?> Get(string id, CancellationToken ct);
    Task<MediaItem> Create(MediaItem item, CancellationToken ct);
    Task Update(string id, string name, string category, string url, string mimeType, List<string> tags, CancellationToken ct);
    Task Delete(string id, CancellationToken ct);
}

/// <summary>
/// Triển khai truy cập dữ liệu media.
/// </summary>
public sealed class MediaDL(NpgsqlDataSource db) : IMediaDL
{
    public async Task<List<MediaItem>> List(string fanpageId, string category, CancellationToken ct)
    {
        // Lấy danh sách media theo filter.
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.ListMedia(conn, fanpageId, category);
    }

    public async Task<MediaItem?> Get(string id, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetMedia(conn, id);
    }

    public async Task<MediaItem> Create(MediaItem item, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.CreateMedia(conn, item);
    }

    public async Task Update(string id, string name, string category, string url, string mimeType, List<string> tags, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpdateMedia(conn, id, name, category, url, mimeType, tags);
    }

    public async Task Delete(string id, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.DeleteMedia(conn, id);
    }
}
