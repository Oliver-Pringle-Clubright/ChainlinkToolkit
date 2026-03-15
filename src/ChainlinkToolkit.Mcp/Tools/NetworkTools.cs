using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class NetworkTools
{
    [McpServerTool, Description("Get the current status of a blockchain network including block number, gas price, and connectivity")]
    public static async Task<string> get_network_status(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network to query (e.g., 1 for Ethereum mainnet, 11155111 for Sepolia)")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<INetworkService>();
        var result = await service.GetNetworkStatusAsync(chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("List all configured blockchain networks and their settings")]
    public static async Task<string> list_networks(
        IServiceProvider serviceProvider)
    {
        var service = serviceProvider.GetRequiredService<INetworkService>();
        var result = await service.ListNetworksAsync();
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the current gas price for a blockchain network")]
    public static async Task<string> get_gas_price(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network to query")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<INetworkService>();
        var result = await service.GetGasPriceAsync(chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the latest block number for a blockchain network")]
    public static async Task<string> get_block_number(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network to query")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<INetworkService>();
        var result = await service.GetBlockNumberAsync(chainId);
        return JsonSerializer.Serialize(new { blockNumber = result, chainId });
    }
}
