using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IPriceFeedService
{
    Task<PriceFeedResult> GetPriceAsync(string pair, int chainId);
    Task<PriceFeedResult> GetPriceByAddressAsync(string feedAddress, int chainId);
    Task<IReadOnlyList<PriceFeedInfo>> ListPriceFeedsAsync(int chainId);
    Task<IReadOnlyList<PriceFeedSnapshot>> GetPriceHistoryAsync(string pair, int chainId, int limit = 50);
    Task<PriceFeedResult> MonitorPriceFeedAsync(string pair, int chainId);
}
