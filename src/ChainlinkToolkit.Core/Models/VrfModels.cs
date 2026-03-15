namespace ChainlinkToolkit.Core.Models;

public record VrfSubscriptionInfo(
    string SubscriptionId,
    string Owner,
    decimal LinkBalance,
    decimal NativeBalance,
    List<string> Consumers,
    int ChainId,
    DateTime QueriedAt);

public record VrfRequestResult(
    string RequestId,
    string TransactionHash,
    string SubscriptionId,
    uint NumWords,
    int ChainId);

public record VrfConsumerDetail(
    string ConsumerAddress,
    DateTime? DateAdded,
    int TotalRequests,
    int TotalFulfillments,
    decimal TotalSpentLink,
    decimal TotalSpentNative,
    DateTime? LastFulfillment);
