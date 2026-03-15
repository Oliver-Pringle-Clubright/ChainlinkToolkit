using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class DashboardTools
{
    [McpServerTool, Description("Get a cross-chain dashboard summary aggregating VRF subscriptions, Functions subscriptions, Automation upkeeps, and recent transactions across all enabled networks")]
    public static async Task<string> get_cross_chain_dashboard(
        IServiceProvider serviceProvider)
    {
        var networkRepo = serviceProvider.GetRequiredService<NetworkRepository>();
        var vrfRepo = serviceProvider.GetRequiredService<VrfSubscriptionRepository>();
        var subRepo = serviceProvider.GetRequiredService<SubscriptionRepository>();
        var autoRepo = serviceProvider.GetRequiredService<AutomationUpkeepRepository>();
        var txRepo = serviceProvider.GetRequiredService<TransactionRepository>();

        var networks = await networkRepo.GetAllAsync();
        var enabledNetworks = networks.Where(n => n.IsEnabled).ToList();

        var allVrfSubs = await vrfRepo.GetAllAsync();
        var allFuncSubs = await subRepo.GetAllAsync();

        var allUpkeeps = new List<AutomationUpkeepRecord>();
        foreach (var net in enabledNetworks)
        {
            var upkeeps = await autoRepo.GetAllAsync(net.ChainId);
            allUpkeeps.AddRange(upkeeps);
        }

        var recentTxCount = await txRepo.GetCountSinceAsync(DateTime.UtcNow.AddHours(-24));
        var recentTx = await txRepo.GetRecentAcrossAllChainsAsync(20);

        decimal totalVrfLink = allVrfSubs.Sum(s => s.LinkBalance);
        decimal totalFuncLink = allFuncSubs.Sum(s => s.LinkBalance);
        decimal totalAutoLink = allUpkeeps.Sum(u => u.Balance);
        decimal totalLink = totalVrfLink + totalFuncLink + totalAutoLink;

        var perChain = enabledNetworks.Select(net =>
        {
            var netVrf = allVrfSubs.Where(s => s.ChainId == net.ChainId).ToList();
            var netFunc = allFuncSubs.Where(s => s.ChainId == net.ChainId).ToList();
            var netUpkeeps = allUpkeeps.Where(u => u.ChainId == net.ChainId).ToList();

            return new
            {
                Network = net.Name,
                net.ChainId,
                VrfSubscriptions = netVrf.Count,
                FunctionsSubscriptions = netFunc.Count,
                AutomationUpkeeps = netUpkeeps.Count,
                TotalLINK = netVrf.Sum(s => s.LinkBalance) + netFunc.Sum(s => s.LinkBalance) + netUpkeeps.Sum(u => u.Balance)
            };
        }).ToList();

        var lowBalanceAlerts = allVrfSubs.Where(s => s.LinkBalance < 1m)
            .Select(s => new { Type = "VRF", s.SubscriptionId, s.ChainId, s.LinkBalance })
            .Cast<object>()
            .Concat(allFuncSubs.Where(s => s.LinkBalance < 1m)
                .Select(s => new { Type = "Functions", s.SubscriptionId, s.ChainId, s.LinkBalance })
                .Cast<object>())
            .Concat(allUpkeeps.Where(u => u.Balance < 1m)
                .Select(u => new { Type = "Automation", SubscriptionId = (long)0, u.ChainId, LinkBalance = u.Balance })
                .Cast<object>())
            .ToList();

        var result = new
        {
            Summary = new
            {
                TotalLINK = totalLink,
                ActiveSubscriptions = allVrfSubs.Count + allFuncSubs.Count + allUpkeeps.Count,
                ChainsConnected = enabledNetworks.Count,
                TransactionsLast24h = recentTxCount
            },
            PerChain = perChain,
            LowBalanceAlerts = lowBalanceAlerts,
            RecentTransactions = recentTx.Select(tx => new
            {
                tx.TransactionHash,
                From = tx.From,
                To = tx.To,
                tx.Method,
                tx.Success,
                tx.ChainId,
                tx.Timestamp
            }).ToList()
        };

        return JsonSerializer.Serialize(result);
    }
}
