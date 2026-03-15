namespace ChainlinkToolkit.Core.Models;

public record SwapQuote(
    decimal InputNative,
    decimal ExpectedLinkOut,
    decimal PriceImpactPercent,
    decimal MinLinkOut,
    string RouterAddress,
    string PoolFee,
    int ChainId);

public record SwapResult(
    bool Success,
    string? TransactionHash,
    decimal NativeSpent,
    decimal LinkReceived,
    int ChainId,
    string? Error);

public record LinkPrice(
    decimal PriceInNative,
    decimal PriceInUsd,
    int ChainId,
    string Source);
