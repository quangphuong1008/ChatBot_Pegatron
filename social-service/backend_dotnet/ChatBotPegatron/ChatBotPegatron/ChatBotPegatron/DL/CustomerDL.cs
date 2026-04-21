using Npgsql;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho đối tượng customer.
/// </summary>
public interface ICustomerDL
{
    Task<List<Customer>> List(string fanpageId, string stage, string search, int limit, int offset, CancellationToken ct);
    Task<Customer?> Get(string id, CancellationToken ct);
    Task<Customer> Upsert(string fanpageId, string senderId, string channel, CancellationToken ct);
    Task Update(string id, string name, string phone, string stage, string notes, int leadScore, CancellationToken ct);
    Task UpdatePhoneOnlyWhenEmpty(string customerId, string phone, CancellationToken ct);
    Task UpdateBasicInfo(string customerId, string name, string avatarUrl, CancellationToken ct);
}

/// <summary>
/// Triển khai truy cập dữ liệu customer.
/// </summary>
public sealed class CustomerDL(NpgsqlDataSource db) : ICustomerDL
{
    public async Task<List<Customer>> List(string fanpageId, string stage, string search, int limit, int offset, CancellationToken ct)
    {
        // Query danh sách customer theo điều kiện lọc.
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.ListCustomers(conn, fanpageId, stage, search, limit, offset);
    }

    public async Task<Customer?> Get(string id, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.GetCustomer(conn, id);
    }

    public async Task<Customer> Upsert(string fanpageId, string senderId, string channel, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        return await Repo.UpsertCustomer(conn, fanpageId, senderId, channel);
    }

    public async Task Update(string id, string name, string phone, string stage, string notes, int leadScore, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpdateCustomer(conn, id, name, phone, stage, notes, leadScore);
    }

    public async Task UpdatePhoneOnlyWhenEmpty(string customerId, string phone, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpdateCustomerPhone(conn, customerId, phone);
    }

    public async Task UpdateBasicInfo(string customerId, string name, string avatarUrl, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpdateCustomerBasicInfo(conn, customerId, name, avatarUrl);
    }
}
