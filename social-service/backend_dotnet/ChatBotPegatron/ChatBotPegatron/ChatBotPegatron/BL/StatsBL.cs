using ChatBotPegatron.DL;

namespace ChatBotPegatron.BL;

/// <summary>
/// Nghiệp vụ thống kê.
/// </summary>
public interface IStatsBL
{
    Task<StatsSummary> Summary(CancellationToken ct);
    Task<List<ConversionPoint>> Conversion(CancellationToken ct);
}

/// <summary>
/// Triển khai nghiệp vụ thống kê.
/// </summary>
public sealed class StatsBL(IStatsDL statsDL) : IStatsBL
{
    public Task<StatsSummary> Summary(CancellationToken ct) => statsDL.Summary(ct);
    public Task<List<ConversionPoint>> Conversion(CancellationToken ct) => statsDL.Conversion(ct);
}
