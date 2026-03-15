using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class BulkOperationTools
{
    [McpServerTool, Description("Add a consumer contract to multiple VRF subscriptions across chains in one operation")]
    public static async Task<string> bulk_add_vrf_consumers(
        IServiceProvider serviceProvider,
        [Description("The consumer contract address to add")] string consumerAddress,
        [Description("JSON array of objects with subscriptionId (string) and chainId (int)")] string subscriptionIdsJson)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var targets = JsonSerializer.Deserialize<List<VrfTarget>>(subscriptionIdsJson) ?? new();

        var results = new List<object>();
        foreach (var target in targets)
        {
            try
            {
                var result = await service.AddConsumerAsync(target.SubscriptionId, consumerAddress, target.ChainId);
                results.Add(new { target.SubscriptionId, target.ChainId, result.Success, result.TransactionHash, Error = (string?)null });
            }
            catch (Exception ex)
            {
                results.Add(new { target.SubscriptionId, target.ChainId, Success = false, TransactionHash = (string?)null, Error = ex.Message });
            }
        }

        return JsonSerializer.Serialize(new
        {
            totalRequested = targets.Count,
            succeeded = results.Count(r => ((dynamic)r).Success),
            failed = results.Count(r => !((dynamic)r).Success),
            results
        });
    }

    [McpServerTool, Description("Remove a consumer contract from multiple VRF subscriptions across chains in one operation")]
    public static async Task<string> bulk_remove_vrf_consumers(
        IServiceProvider serviceProvider,
        [Description("The consumer contract address to remove")] string consumerAddress,
        [Description("JSON array of objects with subscriptionId (string) and chainId (int)")] string subscriptionIdsJson)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var targets = JsonSerializer.Deserialize<List<VrfTarget>>(subscriptionIdsJson) ?? new();

        var results = new List<object>();
        foreach (var target in targets)
        {
            try
            {
                var result = await service.RemoveConsumerAsync(target.SubscriptionId, consumerAddress, target.ChainId);
                results.Add(new { target.SubscriptionId, target.ChainId, result.Success, result.TransactionHash, Error = (string?)null });
            }
            catch (Exception ex)
            {
                results.Add(new { target.SubscriptionId, target.ChainId, Success = false, TransactionHash = (string?)null, Error = ex.Message });
            }
        }

        return JsonSerializer.Serialize(new
        {
            totalRequested = targets.Count,
            succeeded = results.Count(r => ((dynamic)r).Success),
            failed = results.Count(r => !((dynamic)r).Success),
            results
        });
    }

    [McpServerTool, Description("Add a consumer contract to multiple Functions subscriptions across chains in one operation")]
    public static async Task<string> bulk_add_functions_consumers(
        IServiceProvider serviceProvider,
        [Description("The consumer contract address to add")] string consumerAddress,
        [Description("JSON array of objects with subscriptionId (long) and chainId (int)")] string subscriptionIdsJson)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var targets = JsonSerializer.Deserialize<List<FunctionsTarget>>(subscriptionIdsJson) ?? new();

        var results = new List<object>();
        foreach (var target in targets)
        {
            try
            {
                var result = await service.AddConsumerAsync((ulong)target.SubscriptionId, consumerAddress, target.ChainId);
                results.Add(new { target.SubscriptionId, target.ChainId, result.Success, result.TransactionHash, Error = (string?)null });
            }
            catch (Exception ex)
            {
                results.Add(new { target.SubscriptionId, target.ChainId, Success = false, TransactionHash = (string?)null, Error = ex.Message });
            }
        }

        return JsonSerializer.Serialize(new
        {
            totalRequested = targets.Count,
            succeeded = results.Count(r => ((dynamic)r).Success),
            failed = results.Count(r => !((dynamic)r).Success),
            results
        });
    }

    [McpServerTool, Description("Remove a consumer contract from multiple Functions subscriptions across chains in one operation")]
    public static async Task<string> bulk_remove_functions_consumers(
        IServiceProvider serviceProvider,
        [Description("The consumer contract address to remove")] string consumerAddress,
        [Description("JSON array of objects with subscriptionId (long) and chainId (int)")] string subscriptionIdsJson)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var targets = JsonSerializer.Deserialize<List<FunctionsTarget>>(subscriptionIdsJson) ?? new();

        var results = new List<object>();
        foreach (var target in targets)
        {
            try
            {
                var result = await service.RemoveConsumerAsync((ulong)target.SubscriptionId, consumerAddress, target.ChainId);
                results.Add(new { target.SubscriptionId, target.ChainId, result.Success, result.TransactionHash, Error = (string?)null });
            }
            catch (Exception ex)
            {
                results.Add(new { target.SubscriptionId, target.ChainId, Success = false, TransactionHash = (string?)null, Error = ex.Message });
            }
        }

        return JsonSerializer.Serialize(new
        {
            totalRequested = targets.Count,
            succeeded = results.Count(r => ((dynamic)r).Success),
            failed = results.Count(r => !((dynamic)r).Success),
            results
        });
    }

    [McpServerTool, Description("Fund multiple VRF subscriptions with LINK tokens in one operation")]
    public static async Task<string> bulk_fund_vrf_subscriptions(
        IServiceProvider serviceProvider,
        [Description("JSON array of objects with subscriptionId (string), chainId (int), and linkAmount (decimal)")] string fundingRequestsJson)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var requests = JsonSerializer.Deserialize<List<VrfFundingRequest>>(fundingRequestsJson) ?? new();

        var results = new List<object>();
        foreach (var request in requests)
        {
            try
            {
                var result = await service.FundSubscriptionAsync(request.SubscriptionId, request.LinkAmount, request.ChainId);
                results.Add(new { request.SubscriptionId, request.ChainId, request.LinkAmount, result.Success, result.TransactionHash, Error = (string?)null });
            }
            catch (Exception ex)
            {
                results.Add(new { request.SubscriptionId, request.ChainId, request.LinkAmount, Success = false, TransactionHash = (string?)null, Error = ex.Message });
            }
        }

        return JsonSerializer.Serialize(new
        {
            totalRequested = requests.Count,
            succeeded = results.Count(r => ((dynamic)r).Success),
            failed = results.Count(r => !((dynamic)r).Success),
            results
        });
    }

    [McpServerTool, Description("Fund multiple Functions subscriptions with LINK tokens in one operation")]
    public static async Task<string> bulk_fund_functions_subscriptions(
        IServiceProvider serviceProvider,
        [Description("JSON array of objects with subscriptionId (long), chainId (int), and linkAmount (decimal)")] string fundingRequestsJson)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var requests = JsonSerializer.Deserialize<List<FunctionsFundingRequest>>(fundingRequestsJson) ?? new();

        var results = new List<object>();
        foreach (var request in requests)
        {
            try
            {
                var result = await service.FundSubscriptionAsync((ulong)request.SubscriptionId, request.LinkAmount, request.ChainId);
                results.Add(new { request.SubscriptionId, request.ChainId, request.LinkAmount, result.Success, result.TransactionHash, Error = (string?)null });
            }
            catch (Exception ex)
            {
                results.Add(new { request.SubscriptionId, request.ChainId, request.LinkAmount, Success = false, TransactionHash = (string?)null, Error = ex.Message });
            }
        }

        return JsonSerializer.Serialize(new
        {
            totalRequested = requests.Count,
            succeeded = results.Count(r => ((dynamic)r).Success),
            failed = results.Count(r => !((dynamic)r).Success),
            results
        });
    }

    private record VrfTarget(string SubscriptionId, int ChainId);
    private record FunctionsTarget(long SubscriptionId, int ChainId);
    private record VrfFundingRequest(string SubscriptionId, int ChainId, decimal LinkAmount);
    private record FunctionsFundingRequest(long SubscriptionId, int ChainId, decimal LinkAmount);
}
