namespace ChainlinkToolkit.Core.Models;

public record PriceFeedResult(
    string Pair,
    string FeedAddress,
    decimal Price,
    int Decimals,
    long RoundId,
    DateTime UpdatedAt,
    int ChainId);

public record PriceFeedSnapshot(
    int Id,
    string Pair,
    string FeedAddress,
    decimal Price,
    long RoundId,
    int ChainId,
    DateTime CapturedAt);

public record PriceFeedInfo(
    string Pair,
    string Address,
    int Decimals,
    string Description);
