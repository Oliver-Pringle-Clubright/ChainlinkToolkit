namespace ChainlinkToolkit.Core.Models;

public record TransactionResult(
    string TransactionHash,
    bool Success,
    long GasUsed,
    string? ContractAddress,
    int ChainId,
    DateTime Timestamp);

public record TransactionInfo(
    int Id,
    string TransactionHash,
    string From,
    string To,
    decimal Value,
    string? Method,
    long GasUsed,
    bool Success,
    int ChainId,
    DateTime Timestamp);

public record ContractCallResult(
    object? Result,
    string ResultType,
    string ContractAddress,
    string Method);

public record DeploymentResult(
    string ContractAddress,
    string TransactionHash,
    int ChainId);
