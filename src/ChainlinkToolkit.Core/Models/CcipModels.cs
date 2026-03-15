namespace ChainlinkToolkit.Core.Models;

public record CcipMessageStatus(
    string MessageId,
    string SourceChain,
    string DestChain,
    string Status,
    string? TransactionHash,
    DateTime SentAt,
    DateTime? CompletedAt);

public record CcipFeeEstimate(
    decimal FeeInLink,
    decimal FeeInNative,
    string SourceChain,
    string DestChain);

public record CcipSendResult(
    string MessageId,
    string TransactionHash,
    int SourceChainId,
    int DestChainId);

public record CcipLane(
    string SourceNetwork,
    int SourceChainId,
    string DestNetwork,
    int DestChainId,
    bool IsActive);
