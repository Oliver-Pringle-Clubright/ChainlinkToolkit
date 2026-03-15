namespace ChainlinkToolkit.Core.Models;

public record VrfRequestHistoryEntry(
    string RequestId,
    string SubscriptionId,
    int ChainId,
    string Status,        // "Pending", "Fulfilled", "Failed"
    uint NumWords,
    string? KeyHash,
    string? TxHash,
    DateTime RequestedAt,
    DateTime? FulfilledAt,
    string? FulfillmentTxHash,
    string? ErrorMessage);

public record FunctionsRequestHistoryEntry(
    string RequestId,
    long SubscriptionId,
    int ChainId,
    string Status,         // "Pending", "Fulfilled", "TimedOut", "Failed"
    string? Source,
    string? Response,
    string? ErrorMessage,
    uint GasUsed,
    DateTime RequestedAt,
    DateTime? CompletedAt);

public record RequestSummary(
    int TotalVrfRequests,
    int PendingVrfRequests,
    int FulfilledVrfRequests,
    int FailedVrfRequests,
    int TotalFunctionsRequests,
    int PendingFunctionsRequests,
    int FulfilledFunctionsRequests,
    int FailedFunctionsRequests);
