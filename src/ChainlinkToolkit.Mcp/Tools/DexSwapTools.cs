using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class DexSwapTools
{
    [McpServerTool, Description("Get a swap quote for exchanging native currency (ETH/MATIC) for LINK tokens via Uniswap V3")]
    public static async Task<string> get_swap_quote(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network (1=Ethereum, 42161=Arbitrum, 137=Polygon, 11155111=Sepolia)")] int chainId,
        [Description("The amount of native currency to swap (e.g., 0.1 for 0.1 ETH)")] decimal nativeAmount,
        [Description("Maximum acceptable slippage percentage (default 0.5)")] decimal slippagePercent = 0.5m)
    {
        var service = serviceProvider.GetRequiredService<IDexSwapService>();
        var result = await service.GetSwapQuoteAsync(chainId, nativeAmount, slippagePercent);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Swap native currency (ETH/MATIC) for LINK tokens via Uniswap V3. WARNING: This sends a real on-chain transaction and spends funds from the active wallet.")]
    public static async Task<string> swap_native_for_link(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network (1=Ethereum, 42161=Arbitrum, 137=Polygon, 11155111=Sepolia)")] int chainId,
        [Description("The amount of native currency to swap (e.g., 0.1 for 0.1 ETH)")] decimal nativeAmount,
        [Description("Maximum acceptable slippage percentage (default 0.5)")] decimal slippagePercent = 0.5m)
    {
        var service = serviceProvider.GetRequiredService<IDexSwapService>();
        var result = await service.SwapNativeForLinkAsync(chainId, nativeAmount, slippagePercent);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the current LINK token price in native currency and USD on a specific chain")]
    public static async Task<string> get_link_price(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network (1=Ethereum, 42161=Arbitrum, 137=Polygon, 11155111=Sepolia)")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IDexSwapService>();
        var result = await service.GetLinkPriceAsync(chainId);
        return JsonSerializer.Serialize(result);
    }
}
