using Microsoft.AspNetCore.Mvc;
using ChatBotPegatron.BL;
using ChatBotPegatron.Infrastructure;

namespace ChatBotPegatron.Controller;

/// <summary>
/// Controller quản lý khách hàng.
/// </summary>
[ApiController]
[Route("api/customers")]
[ServiceFilter(typeof(JwtAuthorizeFilter))]
public sealed class CustomersController(ICustomerBL customerBL) : ControllerBase
{
    /// <summary>
    /// Lấy danh sách khách hàng có lọc theo query.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string fanpageId = "", [FromQuery] string stage = "", [FromQuery] string search = "", [FromQuery] int limit = 50, [FromQuery] int offset = 0, CancellationToken ct = default)
        => Ok(await customerBL.List(fanpageId, stage, search, limit, offset, ct));

    /// <summary>
    /// Lấy chi tiết khách hàng theo id.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id, CancellationToken ct)
    {
        var item = await customerBL.Get(id, ct);
        return item is null ? NotFound(new { error = "not found" }) : Ok(item);
    }

    /// <summary>
    /// Cập nhật thông tin khách hàng.
    /// </summary>
    [HttpPatch("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateCustomerBody body, CancellationToken ct)
    {
        var (ok, error) = await customerBL.Update(id, body, ct);
        if (!ok) return error == "not found" ? NotFound(new { error = "not found" }) : BadRequest(new { error });
        return Ok(new { id });
    }
}
