using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class AutomationTools
{
    [McpServerTool, Description("Register a new Chainlink Automation upkeep")]
    public static async Task<string> register_upkeep(
        IServiceProvider serviceProvider,
        [Description("A friendly name for the upkeep")] string name,
        [Description("The target contract address to automate")] string targetAddress,
        [Description("The gas limit for the upkeep execution")] uint gasLimit,
        [Description("The amount of LINK tokens to fund the upkeep with")] decimal linkFunding,
        [Description("Hex-encoded check data to pass to the checkUpkeep function")] string checkDataHex,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IAutomationService>();
        var checkData = Convert.FromHexString(checkDataHex.StartsWith("0x") ? checkDataHex[2..] : checkDataHex);
        var result = await service.RegisterUpkeepAsync(name, targetAddress, gasLimit, linkFunding, checkData, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get details of a Chainlink Automation upkeep")]
    public static async Task<string> get_upkeep(
        IServiceProvider serviceProvider,
        [Description("The upkeep ID to query")] string upkeepId,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IAutomationService>();
        var result = await service.GetUpkeepAsync(upkeepId, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Fund a Chainlink Automation upkeep with LINK tokens")]
    public static async Task<string> fund_upkeep(
        IServiceProvider serviceProvider,
        [Description("The upkeep ID to fund")] string upkeepId,
        [Description("The amount of LINK tokens to add")] decimal linkAmount,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IAutomationService>();
        var result = await service.FundUpkeepAsync(upkeepId, linkAmount, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Pause a Chainlink Automation upkeep")]
    public static async Task<string> pause_upkeep(
        IServiceProvider serviceProvider,
        [Description("The upkeep ID to pause")] string upkeepId,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IAutomationService>();
        var result = await service.PauseUpkeepAsync(upkeepId, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Unpause a previously paused Chainlink Automation upkeep")]
    public static async Task<string> unpause_upkeep(
        IServiceProvider serviceProvider,
        [Description("The upkeep ID to unpause")] string upkeepId,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IAutomationService>();
        var result = await service.UnpauseUpkeepAsync(upkeepId, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Cancel a Chainlink Automation upkeep and withdraw remaining LINK")]
    public static async Task<string> cancel_upkeep(
        IServiceProvider serviceProvider,
        [Description("The upkeep ID to cancel")] string upkeepId,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IAutomationService>();
        var result = await service.CancelUpkeepAsync(upkeepId, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("List all Chainlink Automation upkeeps on a specific chain")]
    public static async Task<string> list_upkeeps(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network to query")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IAutomationService>();
        var result = await service.ListUpkeepsAsync(chainId);
        return JsonSerializer.Serialize(result);
    }
}
