using ChatBotPegatron.DL;

namespace ChatBotPegatron.BL;

/// <summary>
/// Nghiệp vụ quality (settings/job/run/result).
/// </summary>
public interface IQualityBL
{
    Task<Dictionary<string, string>> GetSettings(CancellationToken ct);
    Task UpdateSettings(Dictionary<string, string> body, CancellationToken ct);
    Task<List<QualityJob>> ListJobs(CancellationToken ct);
    Task<QualityJob?> GetJob(string id, CancellationToken ct);
    Task<QualityJob> CreateJob(QualityJob job, CancellationToken ct);
    Task<bool> UpdateJob(string id, QualityJob body, CancellationToken ct);
    Task DeleteJob(string id, CancellationToken ct);
    Task<string?> TriggerRun(string id, CancellationToken ct);
    Task<string?> TriggerTest(string id, CancellationToken ct);
    Task<List<QualityJobRun>> ListRuns(string id, int limit, CancellationToken ct);
    Task<QualityJobRun?> GetRun(string runId, CancellationToken ct);
    Task<List<QualityResult>> ListResults(string runId, CancellationToken ct);
    Task<List<QualityResult>> ListResultsByConv(string convId, CancellationToken ct);
}

/// <summary>
/// Triển khai nghiệp vụ quality.
/// </summary>
public sealed class QualityBL(IQualityDL qualityDL, QualityScheduler scheduler) : IQualityBL
{
    public async Task<Dictionary<string, string>> GetSettings(CancellationToken ct)
    {
        // Ẩn khóa API khi trả về UI.
        var settings = await qualityDL.GetSettings(ct);
        if (settings.TryGetValue("ai_api_key", out var key) && !string.IsNullOrWhiteSpace(key))
        {
            settings["ai_api_key"] = "••••••••";
        }
        return settings;
    }

    public async Task UpdateSettings(Dictionary<string, string> body, CancellationToken ct)
    {
        foreach (var (k, v) in body)
        {
            await qualityDL.SetSetting(k, v, ct);
        }
    }

    public Task<List<QualityJob>> ListJobs(CancellationToken ct) => qualityDL.ListJobs(ct);
    public Task<QualityJob?> GetJob(string id, CancellationToken ct) => qualityDL.GetJob(id, ct);

    public async Task<QualityJob> CreateJob(QualityJob job, CancellationToken ct)
    {
        // Tạo job và đồng bộ scheduler nếu là cron active.
        await qualityDL.CreateJob(job, ct);
        if (job.Active && job.ScheduleType == "cron")
        {
            await scheduler.ReloadJobs(ct);
        }
        return job;
    }

    public async Task<bool> UpdateJob(string id, QualityJob body, CancellationToken ct)
    {
        // Chỉ update khi job tồn tại.
        var existing = await qualityDL.GetJob(id, ct);
        if (existing is null) return false;
        body.Id = id;
        await qualityDL.UpdateJob(body, ct);
        await scheduler.ReloadJobs(ct);
        return true;
    }

    public async Task DeleteJob(string id, CancellationToken ct)
    {
        // Xóa job và reload scheduler để bỏ lịch chạy cũ.
        await qualityDL.DeleteJob(id, ct);
        await scheduler.ReloadJobs(ct);
    }

    public Task<string?> TriggerRun(string id, CancellationToken ct) => scheduler.TriggerManual(id, ct);
    public Task<string?> TriggerTest(string id, CancellationToken ct) => scheduler.TriggerTest(id, ct);
    public Task<List<QualityJobRun>> ListRuns(string id, int limit, CancellationToken ct) => qualityDL.ListRuns(id, Math.Min(100, Math.Max(1, limit)), ct);
    public Task<QualityJobRun?> GetRun(string runId, CancellationToken ct) => qualityDL.GetRun(runId, ct);
    public Task<List<QualityResult>> ListResults(string runId, CancellationToken ct) => qualityDL.ListResults(runId, ct);
    public Task<List<QualityResult>> ListResultsByConv(string convId, CancellationToken ct) => qualityDL.ListResultsByConversation(convId, ct);
}
