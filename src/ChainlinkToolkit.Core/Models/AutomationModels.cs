namespace ChainlinkToolkit.Core.Models;

public record UpkeepInfo(
    string UpkeepId,
    string Target,
    decimal Balance,
    string Admin,
    uint ExecuteGas,
    bool Paused,
    long LastPerformBlockNumber,
    int ChainId);

public record UpkeepRegistrationResult(
    string UpkeepId,
    string TransactionHash,
    int ChainId);
