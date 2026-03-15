using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class UpkeepAnalyticsTools
{
    [McpServerTool, Description("Get performance analytics for a Chainlink Automation upkeep including success rate, gas usage, and failure analysis")]
    public static async Task<string> get_upkeep_analytics(
        IServiceProvider serviceProvider,
        [Description("The upkeep ID to analyze")] string upkeepId,
        [Description("The chain ID of the network")] int chainId,
        [Description("Maximum number of recent executions to include (default 100)")] int limit = 100)
    {
        var service = serviceProvider.GetRequiredService<IUpkeepAnalyticsService>();
        var result = await service.GetAnalyticsAsync(upkeepId, chainId, limit);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the execution history of a Chainlink Automation upkeep")]
    public static async Task<string> get_upkeep_execution_history(
        IServiceProvider serviceProvider,
        [Description("The upkeep ID to query")] string upkeepId,
        [Description("The chain ID of the network")] int chainId,
        [Description("Maximum number of execution records to return (default 50)")] int limit = 50)
    {
        var service = serviceProvider.GetRequiredService<IUpkeepAnalyticsService>();
        var result = await service.GetExecutionHistoryAsync(upkeepId, chainId, limit);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Sync upkeep execution history from on-chain UpkeepPerformed events into the local database")]
    public static async Task<string> sync_upkeep_history(
        IServiceProvider serviceProvider,
        [Description("The upkeep ID to sync")] string upkeepId,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IUpkeepAnalyticsService>();
        var newRecords = await service.SyncExecutionHistoryAsync(upkeepId, chainId);
        return JsonSerializer.Serialize(new { upkeepId, chainId, newRecordsSynced = newRecords });
    }

    [McpServerTool, Description("Diagnose failures for a Chainlink Automation upkeep by returning only failed executions with their failure reasons")]
    public static async Task<string> diagnose_upkeep_failures(
        IServiceProvider serviceProvider,
        [Description("The upkeep ID to diagnose")] string upkeepId,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IUpkeepAnalyticsService>();
        var history = await service.GetExecutionHistoryAsync(upkeepId, chainId, limit: 200);

        var failures = history.Where(e => !e.Success).ToList();

        var failureGroups = failures
            .Where(e => !string.IsNullOrEmpty(e.FailureReason))
            .GroupBy(e => e.FailureReason!)
            .OrderByDescending(g => g.Count())
            .Select(g => new { Reason = g.Key, Count = g.Count() })
            .ToList();

        var result = new
        {
            upkeepId,
            chainId,
            totalFailures = failures.Count,
            commonReasons = failureGroups,
            recentFailures = failures.Take(20).ToList()
        };

        return JsonSerializer.Serialize(result);
    }
}
