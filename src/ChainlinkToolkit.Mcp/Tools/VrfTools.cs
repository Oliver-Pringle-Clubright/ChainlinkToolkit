using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class VrfTools
{
    [McpServerTool, Description("Get details of a Chainlink VRF V2.5 subscription including balance and consumers")]
    public static async Task<string> get_vrf_subscription(
        IServiceProvider serviceProvider,
        [Description("The VRF subscription ID (uint256 as string)")] string subscriptionId,
        [Description("The chain ID of the network to query")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var result = await service.GetSubscriptionAsync(subscriptionId, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Create a new Chainlink VRF subscription on a specific chain")]
    public static async Task<string> create_vrf_subscription(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network to create the subscription on")] int chainId,
        [Description("Optional email address for the subscription")] string? email = null,
        [Description("Optional project name for the subscription")] string? projectName = null)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var vrfRepo = serviceProvider.GetRequiredService<VrfSubscriptionRepository>();
        var walletService = serviceProvider.GetRequiredService<IWalletService>();
        var settings = serviceProvider.GetRequiredService<ToolkitSettings>();

        var subId = await service.CreateSubscriptionAsync(chainId);

        // Store metadata
        var activeWallet = await walletService.GetActiveWalletAsync();
        if (activeWallet != null)
        {
            var networkName = settings.Networks.Values.FirstOrDefault(n => n.ChainId == chainId)?.Name;
            var subName = projectName != null && networkName != null ? $"{projectName} | {networkName}" : projectName;
            await vrfRepo.UpsertAsync(subId, activeWallet.Address, 0, chainId, email, subName);
        }

        return JsonSerializer.Serialize(new { subscriptionId = subId, chainId, email, projectName });
    }

    [McpServerTool, Description("Create VRF subscriptions on multiple chains at once. Names are auto-generated as '[projectName] | [network]'. If any chain fails, all successfully created subscriptions are rolled back.")]
    public static async Task<string> create_vrf_subscriptions_multi(
        IServiceProvider serviceProvider,
        [Description("Comma-separated chain IDs to create subscriptions on (e.g. '11155111,421614,84532')")] string chainIds,
        [Description("Project name used in subscription naming")] string projectName,
        [Description("Optional email address for the subscriptions")] string? email = null)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var vrfRepo = serviceProvider.GetRequiredService<VrfSubscriptionRepository>();
        var walletService = serviceProvider.GetRequiredService<IWalletService>();
        var settings = serviceProvider.GetRequiredService<ToolkitSettings>();

        var activeWallet = await walletService.GetActiveWalletAsync()
            ?? throw new InvalidOperationException("No active wallet set.");

        var chains = chainIds.Split(',').Select(s => int.Parse(s.Trim())).ToList();
        var created = new List<object>();
        var errors = new List<string>();

        foreach (var chainId in chains)
        {
            var networkName = settings.Networks.Values.FirstOrDefault(n => n.ChainId == chainId)?.Name ?? $"Chain {chainId}";
            try
            {
                var subId = await service.CreateSubscriptionAsync(chainId);
                var subName = $"{projectName} | {networkName}";
                await vrfRepo.UpsertAsync(subId, activeWallet.Address, 0, chainId, email, subName);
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
                var subId = ((dynamic)c).subscriptionId.ToString();
                var cId = (int)((dynamic)c).chainId;
                try
                {
                    await service.CancelSubscriptionAsync(subId, activeWallet.Address, cId);
                    var dbRecord = await vrfRepo.GetBySubscriptionIdAsync(subId, cId);
                    if (dbRecord != null) await vrfRepo.DeleteAsync(dbRecord.Id);
                }
                catch (Exception ex) { rollbackErrors.Add(ex.Message); }
            }
            return JsonSerializer.Serialize(new { success = false, message = "Partial failure — rolled back all created subscriptions", errors, rollbackErrors });
        }

        if (errors.Count > 0)
            return JsonSerializer.Serialize(new { success = false, errors });

        return JsonSerializer.Serialize(new { success = true, subscriptions = created });
    }

    [McpServerTool, Description("Fund a Chainlink VRF subscription with LINK tokens")]
    public static async Task<string> fund_vrf_subscription(
        IServiceProvider serviceProvider,
        [Description("The VRF subscription ID (uint256 as string)")] string subscriptionId,
        [Description("The amount of LINK tokens to add")] decimal linkAmount,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var result = await service.FundSubscriptionAsync(subscriptionId, linkAmount, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Fund a Chainlink VRF subscription with native ETH")]
    public static async Task<string> fund_vrf_subscription_native(
        IServiceProvider serviceProvider,
        [Description("The VRF subscription ID (uint256 as string)")] string subscriptionId,
        [Description("The amount of native ETH to add")] decimal nativeAmount,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var result = await service.FundSubscriptionWithNativeAsync(subscriptionId, nativeAmount, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Cancel a VRF subscription and withdraw all remaining funds (LINK + native) back to the active wallet. If the subscription has consumers, they are removed first.")]
    public static async Task<string> cancel_vrf_subscription(
        IServiceProvider serviceProvider,
        [Description("The VRF subscription ID (uint256 as string)")] string subscriptionId,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var vrfRepo = serviceProvider.GetRequiredService<VrfSubscriptionRepository>();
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

        // Cancel subscription (withdraws all funds)
        var result = await service.CancelSubscriptionAsync(subscriptionId, activeWallet.Address, chainId);

        if (result.Success)
        {
            var dbRecord = await vrfRepo.GetBySubscriptionIdAsync(subscriptionId, chainId);
            if (dbRecord != null) await vrfRepo.DeleteAsync(dbRecord.Id);
        }

        return JsonSerializer.Serialize(new
        {
            result.Success,
            result.TransactionHash,
            consumersRemoved = sub.Consumers.Count,
            linkRefunded = sub.LinkBalance,
            nativeRefunded = sub.NativeBalance
        });
    }

    [McpServerTool, Description("Add a consumer contract address to a Chainlink VRF subscription")]
    public static async Task<string> add_vrf_consumer(
        IServiceProvider serviceProvider,
        [Description("The VRF subscription ID (uint256 as string)")] string subscriptionId,
        [Description("The consumer contract address to add")] string consumerAddress,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var result = await service.AddConsumerAsync(subscriptionId, consumerAddress, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Remove a consumer contract address from a Chainlink VRF subscription")]
    public static async Task<string> remove_vrf_consumer(
        IServiceProvider serviceProvider,
        [Description("The VRF subscription ID (uint256 as string)")] string subscriptionId,
        [Description("The consumer contract address to remove")] string consumerAddress,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var result = await service.RemoveConsumerAsync(subscriptionId, consumerAddress, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Request random numbers from Chainlink VRF")]
    public static async Task<string> request_randomness(
        IServiceProvider serviceProvider,
        [Description("The VRF subscription ID (uint256 as string)")] string subscriptionId,
        [Description("The gas lane key hash")] string keyHash,
        [Description("The number of random words to request")] uint numWords,
        [Description("The gas limit for the callback function")] uint callbackGasLimit,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var result = await service.RequestRandomnessAsync(subscriptionId, keyHash, numWords, callbackGasLimit, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Discover VRF subscriptions owned by an address on a specific chain by scanning on-chain SubscriptionCreated events")]
    public static async Task<string> discover_vrf_subscriptions(
        IServiceProvider serviceProvider,
        [Description("The wallet address to search for owned subscriptions")] string ownerAddress,
        [Description("The chain ID of the network to scan")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IVrfService>();
        var result = await service.DiscoverSubscriptionsByOwnerAsync(ownerAddress, chainId);
        return JsonSerializer.Serialize(result);
    }
}
