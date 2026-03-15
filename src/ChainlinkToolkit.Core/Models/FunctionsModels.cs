namespace ChainlinkToolkit.Core.Models;

public record FunctionsResponse(
    string RequestId,
    byte[]? Response,
    byte[]? Error,
    string? ResponseString,
    string? ErrorString,
    bool IsComplete);

public record FunctionsSendResult(
    string RequestId,
    string TransactionHash,
    ulong SubscriptionId,
    int ChainId);

public record FunctionsSubscriptionInfo(
    ulong SubscriptionId,
    string Owner,
    decimal LinkBalance,
    List<string> Consumers,
    int ChainId,
    DateTime QueriedAt);
