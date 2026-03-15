using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class CcipLifecycleTools
{
    [McpServerTool, Description("Track a CCIP cross-chain message lifecycle including status, latency, and network details")]
    public static async Task<string> track_ccip_message(
        IServiceProvider serviceProvider,
        [Description("The CCIP message ID to track")] string messageId,
        [Description("The source chain ID")] int sourceChainId,
        [Description("The destination chain ID")] int destChainId)
    {
        var service = serviceProvider.GetRequiredService<ICcipLifecycleService>();
        var result = await service.TrackMessageAsync(messageId, sourceChainId, destChainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get a summary of pending, committed, executed, and failed CCIP messages with average latency")]
    public static async Task<string> get_ccip_pending_summary(
        IServiceProvider serviceProvider,
        [Description("Maximum number of recent messages to include (default 50)")] int limit = 50)
    {
        var service = serviceProvider.GetRequiredService<ICcipLifecycleService>();
        var result = await service.GetPendingSummaryAsync(limit);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get recent CCIP cross-chain messages with lifecycle details")]
    public static async Task<string> get_ccip_recent_messages(
        IServiceProvider serviceProvider,
        [Description("Maximum number of messages to return (default 50)")] int limit = 50)
    {
        var service = serviceProvider.GetRequiredService<ICcipLifecycleService>();
        var result = await service.GetRecentMessagesAsync(limit);
        return JsonSerializer.Serialize(result);
    }
}
