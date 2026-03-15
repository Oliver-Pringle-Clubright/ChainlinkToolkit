namespace ChainlinkToolkit.Core.Models;

public record TransactionSimulationResult(
    bool WouldSucceed,
    long EstimatedGas,
    decimal GasCostNative,
    decimal GasCostUsd,
    string? ReturnValue,
    bool WouldRevert,
    string? RevertReason,
    string? DecodedReturnValue);
