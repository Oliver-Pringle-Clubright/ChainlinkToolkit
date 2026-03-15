using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.Logging;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Estimates gas costs for contract calls, including USD conversion via Chainlink price feeds.
/// </summary>
public class GasEstimationService : IGasEstimationService
{
    private readonly EthereumClientManager _clientManager;
    private readonly IPriceFeedService _priceFeed;
    private readonly ILogger<GasEstimationService> _logger;

    public GasEstimationService(
        EthereumClientManager clientManager,
        IPriceFeedService priceFeed,
        ILogger<GasEstimationService> logger)
    {
        _clientManager = clientManager;
        _priceFeed = priceFeed;
        _logger = logger;
    }

    public async Task<GasEstimation> EstimateContractCallAsync(
        string contractAddress, string abi, string functionName, int chainId,
        decimal valueInEth = 0, params object[] args)
    {
        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(abi, contractAddress);
        var function = contract.GetFunction(functionName);

        // Estimate gas units required
        var estimateResult = await function.EstimateGasAsync(args);

        // Get current gas price in wei
        var gasPriceWei = await _clientManager.GetGasPriceAsync(chainId);

        // Get native token symbol from network config
        var symbol = _clientManager.GetNetworkConfig(chainId)?.NativeCurrencySymbol ?? "ETH";

        // Try to get native token USD price from price feed
        decimal usdPrice;
        try
        {
            var price = await _priceFeed.GetPriceAsync($"{symbol}/USD", chainId);
            usdPrice = price.Price;
        }
        catch
        {
            usdPrice = 0;
        }

        // Calculate costs
        var gasUnits = (long)estimateResult.Value;
        var gasPriceGwei = (decimal)gasPriceWei / 1_000_000_000m;
        var costInNative = gasUnits * gasPriceGwei / 1_000_000_000m;
        var costInUsd = costInNative * usdPrice;

        _logger.LogInformation(
            "Gas estimate for {Function} on chain {ChainId}: {GasUnits} units, {GasPriceGwei} Gwei, {CostNative} {Symbol} (~${CostUsd})",
            functionName, chainId, gasUnits, gasPriceGwei, costInNative, symbol, costInUsd);

        return new GasEstimation(
            gasUnits,
            gasPriceGwei,
            costInNative,
            costInUsd,
            symbol,
            usdPrice);
    }
}
