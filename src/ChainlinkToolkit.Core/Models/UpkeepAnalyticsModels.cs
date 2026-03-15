namespace ChainlinkToolkit.Core.Models;

public record UpkeepExecutionRecord(
    string UpkeepId,
    int ChainId,
    string TxHash,
    long BlockNumber,
    long GasUsed,
    bool Success,
    string? FailureReason,
    DateTime ExecutedAt);

public record UpkeepAnalytics(
    string UpkeepId,
    int ChainId,
    string? NetworkName,
    int TotalExecutions,
    int SuccessCount,
    int FailureCount,
    decimal SuccessRate,
    decimal AvgGasUsed,
    decimal TotalGasUsed,
    decimal TotalCostLink,
    List<UpkeepExecutionRecord> RecentExecutions,
    List<string> CommonFailureReasons);
