using Npgsql;
using ChatBotPegatron.BL;

namespace ChatBotPegatron.DL;

/// <summary>
/// Data layer cho hồ sơ ứng viên/candidate profile.
/// </summary>
public interface ICandidateProfileDL
{
    Task Ensure(string customerId, string fanpageId, string channel, string externalUserId, string facebookName, CancellationToken ct);
    Task UpdatePhone(string customerId, string phone, CancellationToken ct);
    Task UpdateIdCard(string customerId, string imageUrl, IdCardInfo info, CancellationToken ct);
}

/// <summary>
/// Triển khai truy cập dữ liệu candidate profile.
/// </summary>
public sealed class CandidateProfileDL(NpgsqlDataSource db) : ICandidateProfileDL
{
    public async Task Ensure(string customerId, string fanpageId, string channel, string externalUserId, string facebookName, CancellationToken ct)
    {
        // Đảm bảo luôn có bản ghi profile tương ứng customer.
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.EnsureCandidateProfile(conn, customerId, fanpageId, channel, externalUserId, facebookName);
    }

    public async Task UpdatePhone(string customerId, string phone, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpdateCandidatePhone(conn, customerId, phone);
    }

    public async Task UpdateIdCard(string customerId, string imageUrl, IdCardInfo info, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await Repo.UpdateCandidateIdCard(conn, customerId, imageUrl, info);
    }
}
