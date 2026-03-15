using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class TransactionSimulationTools
{
    [McpServerTool, Description("Simulate a smart contract function call without broadcasting. Returns whether the call would succeed or revert, estimated gas, gas cost in native token and USD, return value, and decoded revert reason if applicable.")]
    public static async Task<string> simulate_transaction(
        IServiceProvider serviceProvider,
        [Description("The target contract address")] string contractAddress,
        [Description("The function name to call")] string functionName,
        [Description("The chain ID of the network")] int chainId,
        [Description("The contract ABI as a JSON string")] string? abiJson = null,
        [Description("Amount of ETH/native token to send with the call (default 0)")] decimal valueInEth = 0,
        [Description("JSON array of function arguments, e.g. '[\"0xabc...\", 100]'")] string? argsJson = null)
    {
        var service = serviceProvider.GetRequiredService<ITransactionSimulationService>();

        // Parse arguments from JSON array if provided
        object[] args = Array.Empty<object>();
        if (!string.IsNullOrWhiteSpace(argsJson))
        {
            var elements = JsonSerializer.Deserialize<JsonElement[]>(argsJson);
            if (elements != null)
            {
                args = elements.Select(ConvertJsonElement).ToArray();
            }
        }

        // Default to an empty ABI array if not provided — caller should provide ABI for accurate simulation
        var abi = abiJson ?? "[]";

        var result = await service.SimulateCallAsync(contractAddress, abi, functionName, chainId, valueInEth, args);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Simulate a raw transaction with pre-encoded calldata (hex) without broadcasting. Returns whether the call would succeed or revert, estimated gas, gas cost in native token, return value, and revert reason if applicable.")]
    public static async Task<string> simulate_raw_transaction(
        IServiceProvider serviceProvider,
        [Description("The target address")] string toAddress,
        [Description("The pre-encoded transaction data as a hex string (0x-prefixed)")] string dataHex,
        [Description("The chain ID of the network")] int chainId,
        [Description("Amount of ETH/native token to send with the call (default 0)")] decimal valueInEth = 0)
    {
        var service = serviceProvider.GetRequiredService<ITransactionSimulationService>();
        var result = await service.SimulateRawAsync(toAddress, dataHex, chainId, valueInEth);
        return JsonSerializer.Serialize(result);
    }

    /// <summary>
    /// Converts a System.Text.Json JsonElement to a CLR object suitable for Nethereum function calls.
    /// </summary>
    private static object ConvertJsonElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString()!,
            JsonValueKind.Number when element.TryGetInt64(out var l) => l,
            JsonValueKind.Number => element.GetDecimal(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Array => element.EnumerateArray().Select(ConvertJsonElement).ToArray(),
            _ => element.GetRawText()
        };
    }
}
