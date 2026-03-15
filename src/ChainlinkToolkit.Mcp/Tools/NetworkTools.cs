using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Data.Repositories;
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

    [McpServerTool, Description(
        "Add or update a blockchain network configuration. " +
        "The network is persisted to the database and immediately available for use. " +
        "Pass the full network config as a JSON string.")]
    public static async Task<string> add_network(
        IServiceProvider serviceProvider,
        [Description("Display name (e.g. 'BSC', 'Ethereum Sepolia')")] string name,
        [Description("Numeric chain ID (e.g. 56 for BSC, 97 for BSC Testnet)")] int chainId,
        [Description("JSON-RPC endpoint URL")] string rpcUrl,
        [Description("Whether this is a testnet")] bool isTestnet = false,
        [Description("Block explorer URL (e.g. 'https://bscscan.com')")] string? explorerUrl = null,
        [Description("Block explorer API URL (e.g. 'https://api.bscscan.com/api')")] string? blockExplorerApiUrl = null,
        [Description("Native currency symbol (e.g. 'BNB', 'ETH')")] string nativeCurrencySymbol = "ETH",
        [Description("Native currency name (e.g. 'BNB', 'Ether')")] string nativeCurrencyName = "Ether",
        [Description("LINK token contract address on this chain")] string? linkTokenAddress = null,
        [Description("VRF Coordinator V2.5 contract address")] string? vrfCoordinatorAddress = null,
        [Description("CCIP Router contract address")] string? ccipRouterAddress = null,
        [Description("Functions Router contract address")] string? functionsRouterAddress = null,
        [Description("Functions DON ID (e.g. 'fun-ethereum-sepolia-1')")] string? functionsDonId = null,
        [Description("Automation Registry contract address")] string? automationRegistryAddress = null,
        [Description("CCIP chain selector (uint64)")] ulong ccipChainSelector = 0,
        [Description("Price feeds as JSON object, e.g. {\"BNB/USD\":\"0x...\"}")] string? priceFeedsJson = null,
        [Description("Token addresses as JSON object, e.g. {\"LINK\":\"0x...\"}")] string? tokensJson = null)
    {
        var repo = serviceProvider.GetRequiredService<NetworkRepository>();
        var settings = serviceProvider.GetRequiredService<ToolkitSettings>();

        var config = new NetworkConfig
        {
            Name = name,
            ChainId = chainId,
            RpcUrl = rpcUrl,
            IsTestnet = isTestnet,
            ExplorerUrl = explorerUrl,
            BlockExplorerApiUrl = blockExplorerApiUrl,
            NativeCurrencySymbol = nativeCurrencySymbol,
            NativeCurrencyName = nativeCurrencyName,
            LinkTokenAddress = linkTokenAddress,
            VrfCoordinatorAddress = vrfCoordinatorAddress,
            CcipRouterAddress = ccipRouterAddress,
            FunctionsRouterAddress = functionsRouterAddress,
            FunctionsDonId = functionsDonId,
            AutomationRegistryAddress = automationRegistryAddress,
            CcipChainSelector = ccipChainSelector
        };

        if (!string.IsNullOrEmpty(priceFeedsJson))
        {
            var feeds = JsonSerializer.Deserialize<Dictionary<string, string>>(priceFeedsJson);
            if (feeds is not null) config.PriceFeeds = feeds;
        }

        if (!string.IsNullOrEmpty(tokensJson))
        {
            var tokens = JsonSerializer.Deserialize<Dictionary<string, string>>(tokensJson);
            if (tokens is not null) config.Tokens = tokens;
        }

        var configJson = JsonSerializer.Serialize(config);
        await repo.UpsertAsync(name, chainId, rpcUrl, configJson, true);

        // Hydrate into in-memory settings so it's usable immediately
        settings.Networks[name] = config;

        return JsonSerializer.Serialize(new { success = true, name, chainId, rpcUrl, isTestnet });
    }
}
