namespace ChainlinkToolkit.Core.Models;

public record CcipMessageLifecycle(
    string MessageId,
    int SourceChainId,
    int DestChainId,
    string Status,          // "Sent", "Committed", "Executed", "Failed"
    string? SourceTxHash,
    string? DestTxHash,
    DateTime SentAt,
    DateTime? CommittedAt,
    DateTime? ExecutedAt,
    double? LatencySeconds,
    string? SourceNetwork,
    string? DestNetwork);

public record CcipPendingSummary(
    int TotalTracked,
    int Pending,
    int Committed,
    int Executed,
    int Failed,
    double AvgLatencySeconds,
    List<CcipMessageLifecycle> RecentMessages);
