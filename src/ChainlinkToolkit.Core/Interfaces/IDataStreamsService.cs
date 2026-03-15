using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IDataStreamsService
{
    Task<DataStreamReport> GetReportAsync(string feedId, int chainId);
    Task<IReadOnlyList<DataStreamReport>> GetBulkReportsAsync(string[] feedIds, int chainId);
    Task<DataStreamVerificationResult> VerifyReportAsync(byte[] reportData, int chainId);
}
