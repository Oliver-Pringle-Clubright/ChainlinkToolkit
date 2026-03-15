using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nethereum.Util;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Provides network status, gas price, and configuration information for configured chains.
/// </summary>
public class NetworkService : INetworkService
{
    private readonly EthereumClientManager _clientManager;
    private readonly ToolkitSettings _settings;
    private readonly ILogger<NetworkService> _logger;

    public NetworkService(
        EthereumClientManager clientManager,
        IOptions<ToolkitSettings> settings,
        ILogger<NetworkService> logger)
    {
        _clientManager = clientManager;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<NetworkStatus> GetNetworkStatusAsync(int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);

        try
        {
            var blockNumberTask = _clientManager.GetBlockNumberAsync(chainId);
            var gasPriceTask = _clientManager.GetGasPriceAsync(chainId);

            await Task.WhenAll(blockNumberTask, gasPriceTask);

            var blockNumber = await blockNumberTask;
            var gasPriceWei = await gasPriceTask;
            var gasPriceGwei = UnitConversion.Convert.FromWei(gasPriceWei, UnitConversion.EthUnit.Gwei);

            _logger.LogInformation(
                "Network {Name} (chain {ChainId}): block={Block}, gas={GasGwei} gwei",
                config.Name, chainId, blockNumber, gasPriceGwei);

            return new NetworkStatus(
                config.Name,
                chainId,
                blockNumber,
                gasPriceGwei,
                IsConnected: true,
                DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get network status for chain {ChainId}", chainId);
            return new NetworkStatus(
                config.Name,
                chainId,
                BlockNumber: 0,
                GasPriceGwei: 0,
                IsConnected: false,
                DateTime.UtcNow);
        }
    }

    public Task<IReadOnlyList<NetworkConfig>> ListNetworksAsync()
    {
        IReadOnlyList<NetworkConfig> networks = _settings.Networks.Values.ToList().AsReadOnly();
        return Task.FromResult(networks);
    }

    public async Task<GasPrice> GetGasPriceAsync(int chainId)
    {
        var gasPriceWei = await _clientManager.GetGasPriceAsync(chainId);
        var wei = (decimal)gasPriceWei;
        var gwei = UnitConversion.Convert.FromWei(gasPriceWei, UnitConversion.EthUnit.Gwei);

        // For EIP-1559 chains, estimate priority fee as ~1.5 gwei typical
        // and max fee as 2x the base fee. These are approximations.
        var maxPriorityFeePerGas = Math.Max(gwei * 0.1m, 1.5m);
        var maxFeePerGas = gwei * 2m;

        _logger.LogDebug("Gas price on chain {ChainId}: {Gwei} gwei", chainId, gwei);

        return new GasPrice(
            Wei: wei,
            Gwei: gwei,
            MaxFeePerGas: maxFeePerGas,
            MaxPriorityFeePerGas: maxPriorityFeePerGas);
    }

    public async Task<long> GetBlockNumberAsync(int chainId)
    {
        var blockNumber = await _clientManager.GetBlockNumberAsync(chainId);
        _logger.LogDebug("Block number on chain {ChainId}: {BlockNumber}", chainId, blockNumber);
        return blockNumber;
    }

    public NetworkConfig? GetNetworkConfig(int chainId)
    {
        return _clientManager.GetNetworkConfig(chainId);
    }
}
