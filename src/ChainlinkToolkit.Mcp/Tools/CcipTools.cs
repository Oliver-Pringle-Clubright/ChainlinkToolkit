using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class CcipTools
{
    [McpServerTool, Description("Estimate the fee for sending a CCIP cross-chain message")]
    public static async Task<string> estimate_ccip_fee(
        IServiceProvider serviceProvider,
        [Description("The source chain ID")] int sourceChainId,
        [Description("The destination chain ID")] int destChainId,
        [Description("The receiver address on the destination chain")] string receiver,
        [Description("Optional hex-encoded data payload for the message")] string? dataHex = null)
    {
        var service = serviceProvider.GetRequiredService<ICcipService>();
        byte[]? data = null;
        if (!string.IsNullOrEmpty(dataHex))
        {
            data = Convert.FromHexString(dataHex.StartsWith("0x") ? dataHex[2..] : dataHex);
        }
        var result = await service.EstimateFeeAsync(sourceChainId, destChainId, receiver, data);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Send a cross-chain message using Chainlink CCIP")]
    public static async Task<string> send_ccip_message(
        IServiceProvider serviceProvider,
        [Description("The source chain ID")] int sourceChainId,
        [Description("The destination chain ID")] int destChainId,
        [Description("The receiver address on the destination chain")] string receiver,
        [Description("Hex-encoded data payload for the message")] string dataHex,
        [Description("Whether to pay the fee in LINK tokens (false = pay in native currency)")] bool payInLink = false)
    {
        var service = serviceProvider.GetRequiredService<ICcipService>();
        var data = Convert.FromHexString(dataHex.StartsWith("0x") ? dataHex[2..] : dataHex);
        var result = await service.SendMessageAsync(sourceChainId, destChainId, receiver, data, payInLink);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Send a cross-chain message with token transfer using Chainlink CCIP")]
    public static async Task<string> send_ccip_message_with_tokens(
        IServiceProvider serviceProvider,
        [Description("The source chain ID")] int sourceChainId,
        [Description("The destination chain ID")] int destChainId,
        [Description("The receiver address on the destination chain")] string receiver,
        [Description("Hex-encoded data payload for the message")] string dataHex,
        [Description("The token contract address to transfer")] string tokenAddress,
        [Description("The amount of tokens to transfer")] decimal amount,
        [Description("Whether to pay the fee in LINK tokens (false = pay in native currency)")] bool payInLink = false)
    {
        var service = serviceProvider.GetRequiredService<ICcipService>();
        var data = Convert.FromHexString(dataHex.StartsWith("0x") ? dataHex[2..] : dataHex);
        var result = await service.SendMessageWithTokensAsync(sourceChainId, destChainId, receiver, data, tokenAddress, amount, payInLink);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the status of a sent CCIP cross-chain message")]
    public static async Task<string> get_ccip_message_status(
        IServiceProvider serviceProvider,
        [Description("The CCIP message ID")] string messageId,
        [Description("The source chain ID")] int sourceChainId,
        [Description("The destination chain ID")] int destChainId)
    {
        var service = serviceProvider.GetRequiredService<ICcipService>();
        var result = await service.GetMessageStatusAsync(messageId, sourceChainId, destChainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Check if a CCIP lane between two chains is active and available")]
    public static async Task<string> check_ccip_lane(
        IServiceProvider serviceProvider,
        [Description("The source chain ID")] int sourceChainId,
        [Description("The destination chain ID")] int destChainId)
    {
        var service = serviceProvider.GetRequiredService<ICcipService>();
        var result = await service.CheckLaneAsync(sourceChainId, destChainId);
        return JsonSerializer.Serialize(new { sourceChainId, destChainId, isActive = result });
    }

    [McpServerTool, Description("List all available CCIP lanes for cross-chain messaging")]
    public static async Task<string> list_ccip_lanes(
        IServiceProvider serviceProvider)
    {
        var service = serviceProvider.GetRequiredService<ICcipService>();
        var result = await service.ListLanesAsync();
        return JsonSerializer.Serialize(result);
    }
}
