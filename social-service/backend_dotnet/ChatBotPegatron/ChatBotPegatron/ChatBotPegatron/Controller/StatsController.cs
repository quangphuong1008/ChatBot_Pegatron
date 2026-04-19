using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.Controller;

/// <summary>
/// Controller thống kê dashboard.
/// </summary>
[ApiController]
[Route("api/stats")]
[ServiceFilter(typeof(JwtAuthorizeFilter))]
public sealed class StatsController(IStatsBL statsBL) : ControllerBase
{
    /// <summary>
    /// Lấy số liệu tổng quan.
    /// </summary>
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Ok(await statsBL.Summary(ct));

    /// <summary>
    /// Lấy thống kê chuyển đổi theo ngày.
    /// </summary>
    [HttpGet("conversion")]
    public async Task<IActionResult> Conversion(CancellationToken ct) => Ok(await statsBL.Conversion(ct));
}
