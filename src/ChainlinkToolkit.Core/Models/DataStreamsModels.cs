namespace ChainlinkToolkit.Core.Models;

public record DataStreamReport(
    string FeedId,
    decimal Price,
    decimal Bid,
    decimal Ask,
    long Timestamp,
    long BlockNumber);

public record DataStreamVerificationResult(
    string FeedId,
    bool IsValid,
    decimal Price,
    long Timestamp);
