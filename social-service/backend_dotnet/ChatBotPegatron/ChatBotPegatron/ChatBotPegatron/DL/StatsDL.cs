using Npgsql;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho các truy vấn thống kê.
/// </summary>
public interface IStatsDL
{
    Task<StatsSummary> Summary(CancellationToken ct);
    Task<List<ConversionPoint>> Conversion(CancellationToken ct);
}

/// <summary>
/// Triển khai truy vấn thống kê.
/// </summary>
public sealed class StatsDL(NpgsqlDataSource db) : IStatsDL
{
    public async Task<StatsSummary> Summary(CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetStatsSummary(conn);
    }

    public async Task<List<ConversionPoint>> Conversion(CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetConversionStats(conn);
    }
}
