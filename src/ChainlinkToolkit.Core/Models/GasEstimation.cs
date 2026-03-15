namespace ChainlinkToolkit.Core.Models;

public record GasEstimation(
    long EstimatedGasUnits,
    decimal GasPriceGwei,
    decimal CostInNativeToken,
    decimal CostInUsd,
    string NativeTokenSymbol,
    decimal NativeTokenUsdPrice);
