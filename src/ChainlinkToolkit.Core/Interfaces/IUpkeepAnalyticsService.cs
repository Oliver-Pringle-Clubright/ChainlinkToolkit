using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IUpkeepAnalyticsService
{
    Task<UpkeepAnalytics> GetAnalyticsAsync(string upkeepId, int chainId, int limit = 100);
    Task<List<UpkeepExecutionRecord>> GetExecutionHistoryAsync(string upkeepId, int chainId, int limit = 50);
    Task<int> SyncExecutionHistoryAsync(string upkeepId, int chainId);
}
