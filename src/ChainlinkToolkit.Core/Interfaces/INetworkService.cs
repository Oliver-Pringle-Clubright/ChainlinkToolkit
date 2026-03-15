using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface INetworkService
{
    Task<NetworkStatus> GetNetworkStatusAsync(int chainId);
    Task<IReadOnlyList<NetworkConfig>> ListNetworksAsync();
    Task<GasPrice> GetGasPriceAsync(int chainId);
    Task<long> GetBlockNumberAsync(int chainId);
    NetworkConfig? GetNetworkConfig(int chainId);
}
