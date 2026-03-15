namespace ChainlinkToolkit.Core.Models;

public record NetworkStatus(
    string NetworkName,
    int ChainId,
    long BlockNumber,
    decimal GasPriceGwei,
    bool IsConnected,
    DateTime Timestamp);

public record GasPrice(
    decimal Wei,
    decimal Gwei,
    decimal MaxFeePerGas,
    decimal MaxPriorityFeePerGas);
