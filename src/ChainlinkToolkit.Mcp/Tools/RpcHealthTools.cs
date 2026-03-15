using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class RpcHealthTools
{
    [McpServerTool, Description("Get a health report for all configured RPC endpoints including latency, latest block, and circuit breaker state")]
    public static async Task<string> get_rpc_health(
        IServiceProvider serviceProvider)
    {
        var service = serviceProvider.GetRequiredService<IRpcHealthService>();
        var result = await service.GetHealthReportAsync();
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Ping a single RPC endpoint by chain ID and return its health status including latency and circuit breaker state")]
    public static async Task<string> ping_rpc_endpoint(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network to ping (e.g., 1 for Ethereum mainnet, 11155111 for Sepolia)")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IRpcHealthService>();
        var result = await service.PingEndpointAsync(chainId);
        return JsonSerializer.Serialize(result);
    }
}
