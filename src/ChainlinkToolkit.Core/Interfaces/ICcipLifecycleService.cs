using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface ICcipLifecycleService
{
    Task<CcipMessageLifecycle> TrackMessageAsync(string messageId, int sourceChainId, int destChainId);
    Task<CcipPendingSummary> GetPendingSummaryAsync(int limit = 50);
    Task<List<CcipMessageLifecycle>> GetRecentMessagesAsync(int limit = 50);
}
