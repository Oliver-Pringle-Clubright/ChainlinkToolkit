using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IDexSwapService
{
    Task<SwapQuote> GetSwapQuoteAsync(int chainId, decimal nativeAmount, decimal slippagePercent = 0.5m);
    Task<SwapResult> SwapNativeForLinkAsync(int chainId, decimal nativeAmount, decimal slippagePercent = 0.5m);
    Task<LinkPrice> GetLinkPriceAsync(int chainId);
}
