using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class PriceFeedTools
{
    [McpServerTool, Description("Get the current price for a trading pair from a Chainlink price feed")]
    public static async Task<string> get_price(
        IServiceProvider serviceProvider,
        [Description("The trading pair (e.g., 'ETH/USD', 'BTC/USD')")] string pair,
        [Description("The chain ID of the network to query")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IPriceFeedService>();
        var result = await service.GetPriceAsync(pair, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the current price from a Chainlink price feed by its contract address")]
    public static async Task<string> get_price_by_address(
        IServiceProvider serviceProvider,
        [Description("The price feed contract address")] string feedAddress,
        [Description("The chain ID of the network to query")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IPriceFeedService>();
        var result = await service.GetPriceByAddressAsync(feedAddress, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("List all available Chainlink price feeds on a specific chain")]
    public static async Task<string> list_price_feeds(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network to query")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IPriceFeedService>();
        var result = await service.ListPriceFeedsAsync(chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get historical price data for a trading pair from a Chainlink price feed")]
    public static async Task<string> get_price_history(
        IServiceProvider serviceProvider,
        [Description("The trading pair (e.g., 'ETH/USD', 'BTC/USD')")] string pair,
        [Description("The chain ID of the network to query")] int chainId,
        [Description("Maximum number of historical data points to return")] int limit = 50)
    {
        var service = serviceProvider.GetRequiredService<IPriceFeedService>();
        var result = await service.GetPriceHistoryAsync(pair, chainId, limit);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Monitor a Chainlink price feed and get the latest reading")]
    public static async Task<string> monitor_price_feed(
        IServiceProvider serviceProvider,
        [Description("The trading pair to monitor (e.g., 'ETH/USD')")] string pair,
        [Description("The chain ID of the network to monitor")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IPriceFeedService>();
        var result = await service.MonitorPriceFeedAsync(pair, chainId);
        return JsonSerializer.Serialize(result);
    }
}
