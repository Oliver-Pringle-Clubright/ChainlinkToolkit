using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class RequestHistoryTools
{
    [McpServerTool, Description("Get VRF request history. Optionally filter by subscription ID and chain ID, or return all recent requests.")]
    public static async Task<string> get_vrf_request_history(
        IServiceProvider serviceProvider,
        [Description("Optional VRF subscription ID to filter by (uint256 as string)")] string? subscriptionId = null,
        [Description("Optional chain ID to filter by (required when subscriptionId is provided)")] int? chainId = null,
        [Description("Maximum number of requests to return (default: 50)")] int limit = 50)
    {
        var repo = serviceProvider.GetRequiredService<VrfRequestRepository>();

        List<VrfRequestHistoryEntry> entries;

        if (subscriptionId != null && chainId.HasValue)
        {
            entries = await repo.GetBySubscriptionIdAsync(subscriptionId, chainId.Value, limit);
        }
        else
        {
            entries = await repo.GetRecentAsync(limit);
        }

        return JsonSerializer.Serialize(entries);
    }

    [McpServerTool, Description("Get Functions request history. Optionally filter by subscription ID and chain ID, or return all recent requests.")]
    public static async Task<string> get_functions_request_history(
        IServiceProvider serviceProvider,
        [Description("Optional Functions subscription ID to filter by")] long? subscriptionId = null,
        [Description("Optional chain ID to filter by")] int? chainId = null,
        [Description("Maximum number of requests to return (default: 50)")] int limit = 50)
    {
        var repo = serviceProvider.GetRequiredService<FunctionsRequestRepository>();

        // The existing FunctionsRequestRepository only supports GetRecentAsync and GetByRequestIdAsync.
        // Return recent requests, optionally filtering in-memory by subscriptionId and chainId.
        var allRecent = await repo.GetRecentAsync(limit * 2); // fetch extra to allow for filtering

        IEnumerable<FunctionsRequestRecord> filtered = allRecent;

        if (subscriptionId.HasValue)
            filtered = filtered.Where(r => r.SubscriptionId == subscriptionId.Value);

        if (chainId.HasValue)
            filtered = filtered.Where(r => r.ChainId == chainId.Value);

        var results = filtered.Take(limit).Select(r => new FunctionsRequestHistoryEntry(
            r.RequestId,
            r.SubscriptionId,
            r.ChainId,
            r.Status,
            r.Source,
            r.Response,
            ErrorMessage: null,
            GasUsed: 0,
            RequestedAt: r.CreatedAt,
            CompletedAt: null
        )).ToList();

        return JsonSerializer.Serialize(results);
    }

    [McpServerTool, Description("Get the status of a specific VRF request by its request ID and chain ID")]
    public static async Task<string> get_vrf_request_status(
        IServiceProvider serviceProvider,
        [Description("The VRF request ID (bytes32 hex string)")] string requestId,
        [Description("The chain ID of the network")] int chainId)
    {
        var repo = serviceProvider.GetRequiredService<VrfRequestRepository>();
        var entry = await repo.GetByRequestIdAsync(requestId, chainId);

        if (entry == null)
            return JsonSerializer.Serialize(new { found = false, message = $"No VRF request found with ID '{requestId}' on chain {chainId}" });

        return JsonSerializer.Serialize(new { found = true, request = entry });
    }

    [McpServerTool, Description("Get the status of a specific Functions request by its request ID")]
    public static async Task<string> get_functions_request_status(
        IServiceProvider serviceProvider,
        [Description("The Functions request ID (bytes32 hex string)")] string requestId)
    {
        var repo = serviceProvider.GetRequiredService<FunctionsRequestRepository>();
        var record = await repo.GetByRequestIdAsync(requestId);

        if (record == null)
            return JsonSerializer.Serialize(new { found = false, message = $"No Functions request found with ID '{requestId}'" });

        var entry = new FunctionsRequestHistoryEntry(
            record.RequestId,
            record.SubscriptionId,
            record.ChainId,
            record.Status,
            record.Source,
            record.Response,
            ErrorMessage: null,
            GasUsed: 0,
            RequestedAt: record.CreatedAt,
            CompletedAt: null
        );

        return JsonSerializer.Serialize(new { found = true, request = entry });
    }

    [McpServerTool, Description("Get a summary of all VRF and Functions request counts grouped by status")]
    public static async Task<string> get_request_summary(
        IServiceProvider serviceProvider)
    {
        var vrfRepo = serviceProvider.GetRequiredService<VrfRequestRepository>();
        var functionsRepo = serviceProvider.GetRequiredService<FunctionsRequestRepository>();

        // VRF counts
        var totalVrf = await vrfRepo.CountAllAsync();
        var pendingVrf = await vrfRepo.CountByStatusAsync("Pending");
        var fulfilledVrf = await vrfRepo.CountByStatusAsync("Fulfilled");
        var failedVrf = await vrfRepo.CountByStatusAsync("Failed");

        // Functions counts — use in-memory counting from recent records
        // since the existing repo does not expose count methods
        var allFunctions = await functionsRepo.GetRecentAsync(10000);
        var totalFunctions = allFunctions.Count;
        var pendingFunctions = allFunctions.Count(r => r.Status == "Pending");
        var fulfilledFunctions = allFunctions.Count(r => r.Status == "Fulfilled");
        var failedFunctions = allFunctions.Count(r => r.Status == "Failed" || r.Status == "TimedOut");

        var summary = new RequestSummary(
            totalVrf, pendingVrf, fulfilledVrf, failedVrf,
            totalFunctions, pendingFunctions, fulfilledFunctions, failedFunctions);

        return JsonSerializer.Serialize(summary);
    }
}
