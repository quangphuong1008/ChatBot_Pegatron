using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.Controller;

/// <summary>
/// Controller quản lý quality settings/job/run/result.
/// </summary>
[ApiController]
[Route("api/quality")]
[ServiceFilter(typeof(JwtAuthorizeFilter))]
public sealed class QualityController(IQualityBL qualityBL) : ControllerBase
{
    /// <summary>
    /// Lấy toàn bộ cấu hình quality.
    /// </summary>
    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings(CancellationToken ct) => Ok(await qualityBL.GetSettings(ct));

    /// <summary>
    /// Cập nhật cấu hình quality.
    /// </summary>
    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] Dictionary<string, string> body, CancellationToken ct)
    {
        await qualityBL.UpdateSettings(body, ct);
        return Ok(new { status = "ok" });
    }

    /// <summary>
    /// Lấy danh sách quality jobs.
    /// </summary>
    [HttpGet("jobs")]
    public async Task<IActionResult> ListJobs(CancellationToken ct) => Ok(await qualityBL.ListJobs(ct));

    /// <summary>
    /// Tạo quality job.
    /// </summary>
    [HttpPost("jobs")]
    public async Task<IActionResult> CreateJob([FromBody] QualityJob body, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await qualityBL.CreateJob(body, ct));

    /// <summary>
    /// Lấy quality job theo id.
    /// </summary>
    [HttpGet("jobs/{id}")]
    public async Task<IActionResult> GetJob(string id, CancellationToken ct)
    {
        var item = await qualityBL.GetJob(id, ct);
        return item is null ? NotFound(new { error = "job not found" }) : Ok(item);
    }

    /// <summary>
    /// Cập nhật quality job.
    /// </summary>
    [HttpPut("jobs/{id}")]
    public async Task<IActionResult> UpdateJob(string id, [FromBody] QualityJob body, CancellationToken ct)
    {
        var ok = await qualityBL.UpdateJob(id, body, ct);
        return ok ? Ok(body) : NotFound(new { error = "job not found" });
    }

    /// <summary>
    /// Xóa quality job.
    /// </summary>
    [HttpDelete("jobs/{id}")]
    public async Task<IActionResult> DeleteJob(string id, CancellationToken ct)
    {
        await qualityBL.DeleteJob(id, ct);
        return NoContent();
    }

    /// <summary>
    /// Trigger chạy job thủ công.
    /// </summary>
    [HttpPost("jobs/{id}/run")]
    public async Task<IActionResult> RunJob(string id, CancellationToken ct)
    {
        var runId = await qualityBL.TriggerRun(id, ct);
        return runId is null ? NotFound(new { error = "job not found" }) : StatusCode(StatusCodes.Status202Accepted, new { run_id = runId });
    }

    /// <summary>
    /// Trigger chạy test job.
    /// </summary>
    [HttpPost("jobs/{id}/test")]
    public async Task<IActionResult> TestJob(string id, CancellationToken ct)
    {
        var runId = await qualityBL.TriggerTest(id, ct);
        return runId is null ? NotFound(new { error = "job not found" }) : StatusCode(StatusCodes.Status202Accepted, new { run_id = runId });
    }

    /// <summary>
    /// Lấy lịch sử run của job.
    /// </summary>
    [HttpGet("jobs/{id}/runs")]
    public async Task<IActionResult> ListRuns(string id, [FromQuery] int limit = 20, CancellationToken ct = default) =>
        Ok(await qualityBL.ListRuns(id, limit, ct));

    /// <summary>
    /// Lấy chi tiết run.
    /// </summary>
    [HttpGet("runs/{runId}")]
    public async Task<IActionResult> GetRun(string runId, CancellationToken ct)
    {
        var run = await qualityBL.GetRun(runId, ct);
        return run is null ? NotFound(new { error = "run not found" }) : Ok(run);
    }

    /// <summary>
    /// Lấy kết quả theo run.
    /// </summary>
    [HttpGet("runs/{runId}/results")]
    public async Task<IActionResult> ListResults(string runId, CancellationToken ct) => Ok(await qualityBL.ListResults(runId, ct));

    /// <summary>
    /// Lấy kết quả quality theo conversation.
    /// </summary>
    [HttpGet("conversations/{convId}/results")]
    public async Task<IActionResult> ListResultsByConv(string convId, CancellationToken ct) => Ok(await qualityBL.ListResultsByConv(convId, ct));
}
