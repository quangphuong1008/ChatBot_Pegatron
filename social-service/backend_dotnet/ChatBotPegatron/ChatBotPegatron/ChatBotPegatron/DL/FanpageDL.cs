using Npgsql;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho đối tượng fanpage.
/// </summary>
public interface IFanpageDL
{
    Task<List<Fanpage>> List(CancellationToken ct);
    Task<Fanpage?> Get(string id, CancellationToken ct);
    Task<Fanpage?> GetByPageId(string pageId, CancellationToken ct);
    Task<Fanpage> Create(Fanpage fanpage, CancellationToken ct);
    Task Update(Fanpage fanpage, CancellationToken ct);
    Task Delete(string id, CancellationToken ct);
}

/// <summary>
/// Triển khai truy cập dữ liệu fanpage.
/// </summary>
public sealed class FanpageDL(NpgsqlDataSource db) : IFanpageDL
{
    public async Task<List<Fanpage>> List(CancellationToken ct)
    {
        // Mở kết nối và lấy danh sách fanpage.
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.ListFanpages(conn);
    }

    public async Task<Fanpage?> Get(string id, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetFanpage(conn, id);
    }

    public async Task<Fanpage?> GetByPageId(string pageId, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetFanpageByPageId(conn, pageId);
    }

    public async Task<Fanpage> Create(Fanpage fanpage, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.CreateFanpage(conn, fanpage);
    }

    public async Task Update(Fanpage fanpage, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpdateFanpage(conn, fanpage);
    }

    public async Task Delete(string id, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.DeleteFanpage(conn, id);
    }
}
