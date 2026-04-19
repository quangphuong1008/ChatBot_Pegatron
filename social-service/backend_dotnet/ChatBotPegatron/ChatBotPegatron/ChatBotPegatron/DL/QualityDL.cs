using Npgsql;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho module quality.
/// </summary>
public interface IQualityDL
{
    Task<Dictionary<string, string>> GetSettings(CancellationToken ct);
    Task SetSetting(string key, string value, CancellationToken ct);
    Task<List<QualityJob>> ListJobs(CancellationToken ct);
    Task<QualityJob?> GetJob(string id, CancellationToken ct);
    Task CreateJob(QualityJob job, CancellationToken ct);
    Task UpdateJob(QualityJob job, CancellationToken ct);
    Task DeleteJob(string id, CancellationToken ct);
    Task<List<QualityJobRun>> ListRuns(string jobId, int limit, CancellationToken ct);
    Task<QualityJobRun?> GetRun(string runId, CancellationToken ct);
    Task<List<QualityResult>> ListResults(string runId, CancellationToken ct);
    Task<List<QualityResult>> ListResultsByConversation(string convId, CancellationToken ct);
}

/// <summary>
/// Triển khai truy cập dữ liệu quality.
/// </summary>
public sealed class QualityDL(NpgsqlDataSource db) : IQualityDL
{
    public async Task<Dictionary<string, string>> GetSettings(CancellationToken ct)
    {
        // Đọc toàn bộ key/value settings quality.
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetAllQualitySettings(conn);
    }

    public async Task SetSetting(string key, string value, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.SetQualitySetting(conn, key, value);
    }

    public async Task<List<QualityJob>> ListJobs(CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.ListQualityJobs(conn);
    }

    public async Task<QualityJob?> GetJob(string id, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetQualityJob(conn, id);
    }

    public async Task CreateJob(QualityJob job, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.CreateQualityJob(conn, job);
    }

    public async Task UpdateJob(QualityJob job, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpdateQualityJob(conn, job);
    }

    public async Task DeleteJob(string id, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.DeleteQualityJob(conn, id);
    }

    public async Task<List<QualityJobRun>> ListRuns(string jobId, int limit, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.ListQualityJobRuns(conn, jobId, limit);
    }

    public async Task<QualityJobRun?> GetRun(string runId, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetQualityJobRun(conn, runId);
    }

    public async Task<List<QualityResult>> ListResults(string runId, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.ListQualityResults(conn, runId);
    }

    public async Task<List<QualityResult>> ListResultsByConversation(string convId, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.ListQualityResultsByConversation(conn, convId);
    }
}
