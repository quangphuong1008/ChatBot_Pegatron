using ChatBotPegatron.DL;

namespace ChatBotPegatron.BL;

/// <summary>
/// Nghiệp vụ khách hàng.
/// </summary>
public interface ICustomerBL
{
    Task<List<Customer>> List(string fanpageId, string stage, string search, int limit, int offset, CancellationToken ct);
    Task<Customer?> Get(string id, CancellationToken ct);
    Task<(bool ok, string? error)> Update(string id, UpdateCustomerBody body, CancellationToken ct);
    Task<Customer> LookupOrCreate(string fanpageId, string psid, string zaloId, CancellationToken ct);
}

/// <summary>
/// Triển khai nghiệp vụ khách hàng.
/// </summary>
public sealed class CustomerBL(ICustomerDL customerDL) : ICustomerBL
{
    public Task<List<Customer>> List(string fanpageId, string stage, string search, int limit, int offset, CancellationToken ct) =>
        customerDL.List(fanpageId, stage, search, limit, offset, ct);

    public Task<Customer?> Get(string id, CancellationToken ct) => customerDL.Get(id, ct);

    public async Task<(bool ok, string? error)> Update(string id, UpdateCustomerBody body, CancellationToken ct)
    {
        // Đảm bảo customer tồn tại trước khi cập nhật.
        var c = await customerDL.Get(id, ct);
        if (c is null) return (false, "not found");

        // Merge dữ liệu mới với dữ liệu hiện tại để giữ hành vi như backend Go.
        await customerDL.Update(
            id,
            string.IsNullOrWhiteSpace(body.Name) ? c.Name : body.Name,
            string.IsNullOrWhiteSpace(body.Phone) ? c.Phone : body.Phone,
            string.IsNullOrWhiteSpace(body.FunnelStage) ? c.FunnelStage : body.FunnelStage,
            string.IsNullOrWhiteSpace(body.Notes) ? c.Notes : body.Notes,
            body.LeadScore == 0 ? c.LeadScore : body.LeadScore,
            ct
        );
        return (true, null);
    }

    public Task<Customer> LookupOrCreate(string fanpageId, string psid, string zaloId, CancellationToken ct)
    {
        // Xác định kênh từ psid/zaloId rồi upsert customer.
        var channel = string.IsNullOrWhiteSpace(zaloId) ? "messenger" : "zalo";
        var sender = string.IsNullOrWhiteSpace(zaloId) ? psid : zaloId;
        return customerDL.Upsert(fanpageId, sender, channel, ct);
    }
}
