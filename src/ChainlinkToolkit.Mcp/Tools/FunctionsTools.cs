using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class FunctionsTools
{
    [McpServerTool, Description("Send a Chainlink Functions request with JavaScript source code and arguments")]
    public static async Task<string> send_functions_request(
        IServiceProvider serviceProvider,
        [Description("The JavaScript source code to execute")] string source,
        [Description("Array of string arguments to pass to the source code")] string[] args,
        [Description("The Functions subscription ID to use")] ulong subscriptionId,
        [Description("The gas limit for the callback")] uint gasLimit,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var result = await service.SendRequestAsync(source, args, subscriptionId, gasLimit, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the response for a previously sent Chainlink Functions request")]
    public static async Task<string> get_functions_response(
        IServiceProvider serviceProvider,
        [Description("The Functions request ID")] string requestId,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var result = await service.GetResponseAsync(requestId, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get details of a Chainlink Functions subscription including balance and consumers")]
    public static async Task<string> get_functions_subscription(
        IServiceProvider serviceProvider,
        [Description("The Functions subscription ID")] ulong subscriptionId,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var result = await service.GetSubscriptionAsync(subscriptionId, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Create a new Chainlink Functions subscription on a specific chain")]
    public static async Task<string> create_functions_subscription(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network")] int chainId,
        [Description("Optional email address for the subscription")] string? email = null,
        [Description("Optional project name for the subscription")] string? projectName = null)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var subRepo = serviceProvider.GetRequiredService<SubscriptionRepository>();
        var walletService = serviceProvider.GetRequiredService<IWalletService>();
        var settings = serviceProvider.GetRequiredService<ToolkitSettings>();

        var activeWallet = await walletService.GetActiveWalletAsync();
        if (activeWallet != null && !await service.IsAllowlistedAsync(activeWallet.Address, chainId))
            throw new InvalidOperationException($"Wallet not on the Functions allow list for chain {chainId}. Accept Terms of Service at https://functions.chain.link first.");

        var subId = await service.CreateSubscriptionAsync(chainId);
        if (activeWallet != null)
        {
            var networkName = settings.Networks.Values.FirstOrDefault(n => n.ChainId == chainId)?.Name;
            var subName = projectName != null && networkName != null ? $"{projectName} | {networkName}" : projectName;
            await subRepo.UpsertAsync((long)subId, activeWallet.Address, 0, chainId, email, subName);
        }

        return JsonSerializer.Serialize(new { subscriptionId = subId, chainId, email, projectName });
    }

    [McpServerTool, Description("Create Functions subscriptions on multiple chains at once. Names are auto-generated as '[projectName] | [network]'. If any chain fails, all successfully created subscriptions are rolled back.")]
    public static async Task<string> create_functions_subscriptions_multi(
        IServiceProvider serviceProvider,
        [Description("Comma-separated chain IDs to create subscriptions on (e.g. '11155111,421614')")] string chainIds,
        [Description("Project name used in subscription naming")] string projectName,
        [Description("Optional email address for the subscriptions")] string? email = null)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var subRepo = serviceProvider.GetRequiredService<SubscriptionRepository>();
        var walletService = serviceProvider.GetRequiredService<IWalletService>();
        var settings = serviceProvider.GetRequiredService<ToolkitSettings>();

        var activeWallet = await walletService.GetActiveWalletAsync()
            ?? throw new InvalidOperationException("No active wallet set.");

        var chains = chainIds.Split(',').Select(s => int.Parse(s.Trim())).ToList();

        // Pre-check allow list on all chains
        var notAllowed = new List<string>();
        foreach (var chainId in chains)
        {
            if (!await service.IsAllowlistedAsync(activeWallet.Address, chainId))
            {
                var name = settings.Networks.Values.FirstOrDefault(n => n.ChainId == chainId)?.Name ?? $"Chain {chainId}";
                notAllowed.Add(name);
            }
        }
        if (notAllowed.Count > 0)
            return JsonSerializer.Serialize(new { success = false, message = $"Wallet not on Functions allow list for: {string.Join(", ", notAllowed)}. Accept Terms of Service at https://functions.chain.link first." });

        var created = new List<object>();
        var errors = new List<string>();

        foreach (var chainId in chains)
        {
            var networkName = settings.Networks.Values.FirstOrDefault(n => n.ChainId == chainId)?.Name ?? $"Chain {chainId}";
            try
            {
                var subId = await service.CreateSubscriptionAsync(chainId);
                var subName = $"{projectName} | {networkName}";
                await subRepo.UpsertAsync((long)subId, activeWallet.Address, 0, chainId, email, subName);
                created.Add(new { subscriptionId = subId, chainId, network = networkName });
            }
            catch (Exception ex)
            {
                errors.Add($"{networkName} ({chainId}): {ex.Message}");
            }
        }

        // Rollback on partial failure
        if (errors.Count > 0 && created.Count > 0)
        {
            var rollbackErrors = new List<string>();
            foreach (var c in created)
            {
                var subId = (ulong)((dynamic)c).subscriptionId;
                var cId = (int)((dynamic)c).chainId;
                try
                {
                    await service.CancelSubscriptionAsync(subId, activeWallet.Address, cId);
                    var dbRecord = await subRepo.GetBySubscriptionIdAsync((long)subId, cId);
                    if (dbRecord != null) await subRepo.DeleteAsync(dbRecord.Id);
                }
                catch (Exception ex) { rollbackErrors.Add(ex.Message); }
            }
            return JsonSerializer.Serialize(new { success = false, message = "Partial failure — rolled back all created subscriptions", errors, rollbackErrors });
        }

        if (errors.Count > 0)
            return JsonSerializer.Serialize(new { success = false, errors });

        return JsonSerializer.Serialize(new { success = true, subscriptions = created });
    }

    [McpServerTool, Description("Fund a Chainlink Functions subscription with LINK tokens")]
    public static async Task<string> fund_functions_subscription(
        IServiceProvider serviceProvider,
        [Description("The Functions subscription ID to fund")] ulong subscriptionId,
        [Description("The amount of LINK tokens to add")] decimal linkAmount,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var result = await service.FundSubscriptionAsync(subscriptionId, linkAmount, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Add a consumer contract address to a Chainlink Functions subscription")]
    public static async Task<string> add_functions_consumer(
        IServiceProvider serviceProvider,
        [Description("The Functions subscription ID")] ulong subscriptionId,
        [Description("The consumer contract address to add")] string consumerAddress,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var result = await service.AddConsumerAsync(subscriptionId, consumerAddress, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Remove a consumer contract address from a Chainlink Functions subscription")]
    public static async Task<string> remove_functions_consumer(
        IServiceProvider serviceProvider,
        [Description("The Functions subscription ID")] ulong subscriptionId,
        [Description("The consumer contract address to remove")] string consumerAddress,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var result = await service.RemoveConsumerAsync(subscriptionId, consumerAddress, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Cancel a Functions subscription and withdraw all remaining LINK back to the active wallet. If the subscription has consumers, they are removed first.")]
    public static async Task<string> cancel_functions_subscription(
        IServiceProvider serviceProvider,
        [Description("The Functions subscription ID")] ulong subscriptionId,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var subRepo = serviceProvider.GetRequiredService<SubscriptionRepository>();
        var walletService = serviceProvider.GetRequiredService<IWalletService>();

        var activeWallet = await walletService.GetActiveWalletAsync()
            ?? throw new InvalidOperationException("No active wallet set.");

        // Get subscription to check for consumers
        var sub = await service.GetSubscriptionAsync(subscriptionId, chainId);

        // Remove all consumers first
        foreach (var consumer in sub.Consumers)
        {
            await service.RemoveConsumerAsync(subscriptionId, consumer, chainId);
        }

        // Cancel subscription (withdraws all LINK)
        var result = await service.CancelSubscriptionAsync(subscriptionId, activeWallet.Address, chainId);

        if (result.Success)
        {
            var dbRecord = await subRepo.GetBySubscriptionIdAsync((long)subscriptionId, chainId);
            if (dbRecord != null) await subRepo.DeleteAsync(dbRecord.Id);
        }

        return JsonSerializer.Serialize(new
        {
            result.Success,
            result.TransactionHash,
            consumersRemoved = sub.Consumers.Count,
            linkRefunded = sub.LinkBalance
        });
    }

    [McpServerTool, Description("Discover Functions subscriptions owned by an address on a specific chain by scanning on-chain SubscriptionCreated events")]
    public static async Task<string> discover_functions_subscriptions(
        IServiceProvider serviceProvider,
        [Description("The wallet address to search for owned subscriptions")] string ownerAddress,
        [Description("The chain ID of the network to scan")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IFunctionsService>();
        var result = await service.DiscoverSubscriptionsByOwnerAsync(ownerAddress, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("List recent Chainlink Functions requests from the database")]
    public static async Task<string> list_functions_requests(
        IServiceProvider serviceProvider,
        [Description("Maximum number of requests to return (default: 50)")] int limit = 50)
    {
        var repo = serviceProvider.GetRequiredService<FunctionsRequestRepository>();
        var requests = await repo.GetRecentAsync(limit);
        return JsonSerializer.Serialize(requests);
    }
}
