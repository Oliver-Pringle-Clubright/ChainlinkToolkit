using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class ContractTools
{
    [McpServerTool, Description("Deploy a smart contract to a blockchain network")]
    public static async Task<string> deploy_contract(
        IServiceProvider serviceProvider,
        [Description("The contract ABI as a JSON string")] string abi,
        [Description("The compiled contract bytecode (hex-encoded)")] string bytecode,
        [Description("The chain ID of the network to deploy to")] int chainId,
        [Description("Optional JSON array of constructor arguments")] string? constructorArgsJson = null)
    {
        var service = serviceProvider.GetRequiredService<IContractService>();
        var constructorArgs = ParseArgs(constructorArgsJson);
        var result = await service.DeployContractAsync(abi, bytecode, chainId, constructorArgs);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Call a read-only method on a smart contract (no gas cost)")]
    public static async Task<string> call_contract(
        IServiceProvider serviceProvider,
        [Description("The contract address")] string contractAddress,
        [Description("The contract ABI as a JSON string")] string abi,
        [Description("The method name to call")] string method,
        [Description("The chain ID of the network")] int chainId,
        [Description("Optional JSON array of method arguments")] string? argsJson = null)
    {
        var service = serviceProvider.GetRequiredService<IContractService>();
        var args = ParseArgs(argsJson);
        var result = await service.CallContractAsync(contractAddress, abi, method, chainId, args);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Send a state-changing transaction to a smart contract")]
    public static async Task<string> send_contract_transaction(
        IServiceProvider serviceProvider,
        [Description("The contract address")] string contractAddress,
        [Description("The contract ABI as a JSON string")] string abi,
        [Description("The method name to call")] string method,
        [Description("The chain ID of the network")] int chainId,
        [Description("Amount of native currency (ETH) to send with the transaction")] decimal value = 0,
        [Description("Optional JSON array of method arguments")] string? argsJson = null)
    {
        var service = serviceProvider.GetRequiredService<IContractService>();
        var args = ParseArgs(argsJson);
        var result = await service.SendContractTransactionAsync(contractAddress, abi, method, chainId, value, args);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the receipt for a submitted transaction by its hash")]
    public static async Task<string> get_transaction_receipt(
        IServiceProvider serviceProvider,
        [Description("The transaction hash")] string txHash,
        [Description("The chain ID of the network")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IContractService>();
        var result = await service.GetTransactionReceiptAsync(txHash, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the transaction history for the active wallet on a specific chain")]
    public static async Task<string> get_transaction_history(
        IServiceProvider serviceProvider,
        [Description("The chain ID of the network")] int chainId,
        [Description("Maximum number of transactions to return")] int limit = 50)
    {
        var service = serviceProvider.GetRequiredService<IContractService>();
        var result = await service.GetTransactionHistoryAsync(chainId, limit);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Fetch the ABI of a verified contract from a block explorer (Etherscan-compatible)")]
    public static async Task<string> fetch_contract_abi(
        IServiceProvider serviceProvider,
        [Description("The contract address")] string contractAddress,
        [Description("The chain ID of the network")] int chainId,
        [Description("Whether to save the fetched ABI to the saved contracts repository")] bool save = false)
    {
        var explorer = serviceProvider.GetRequiredService<IBlockExplorerService>();
        var abi = await explorer.GetContractAbiAsync(contractAddress, chainId);

        if (abi is null)
            return JsonSerializer.Serialize(new { success = false, error = "Failed to fetch ABI. The contract may not be verified." });

        if (save)
        {
            var repo = serviceProvider.GetRequiredService<ChainlinkToolkit.Data.Repositories.SavedContractRepository>();
            await repo.InsertAsync($"Auto-fetched {contractAddress[..10]}...", contractAddress, chainId, abi);
        }

        return JsonSerializer.Serialize(new { success = true, contractAddress, chainId, abi, saved = save });
    }

    [McpServerTool, Description("Verify a smart contract's source code on a block explorer (Etherscan-compatible)")]
    public static async Task<string> verify_contract(
        IServiceProvider serviceProvider,
        [Description("The contract address to verify")] string contractAddress,
        [Description("The Solidity source code")] string sourceCode,
        [Description("The contract name (e.g. 'MyContract')")] string contractName,
        [Description("The Solidity compiler version (e.g. 'v0.8.20+commit.a1b79de6')")] string compilerVersion,
        [Description("The chain ID of the network")] int chainId,
        [Description("Whether optimization was used during compilation")] bool optimizationUsed = false,
        [Description("Number of optimization runs")] int optimizationRuns = 200,
        [Description("ABI-encoded constructor arguments (hex string, optional)")] string? constructorArguments = null)
    {
        var explorer = serviceProvider.GetRequiredService<IBlockExplorerService>();
        var request = new ChainlinkToolkit.Core.Models.VerifyContractRequest(
            contractAddress, sourceCode, contractName, compilerVersion,
            optimizationUsed, optimizationRuns, constructorArguments);

        var guid = await explorer.SubmitVerificationAsync(request, chainId);
        if (guid is null)
            return JsonSerializer.Serialize(new { success = false, error = "Verification submission failed." });

        // Poll for verification status (every 3 seconds, up to 60 seconds)
        for (int i = 0; i < 20; i++)
        {
            await Task.Delay(3000);
            var status = await explorer.CheckVerificationStatusAsync(guid, chainId);

            if (status is not null && !status.Contains("Pending"))
            {
                var passed = status.Contains("Pass") || status.Contains("Already Verified");
                return JsonSerializer.Serialize(new { success = passed, guid, status, contractAddress, chainId });
            }
        }

        return JsonSerializer.Serialize(new { success = false, guid, status = "Timed out waiting for verification", contractAddress, chainId });
    }

    [McpServerTool, Description("Estimate gas cost for a contract function call")]
    public static async Task<string> estimate_gas(
        IServiceProvider serviceProvider,
        [Description("The contract address")] string contractAddress,
        [Description("The function name to estimate gas for")] string functionName,
        [Description("The chain ID of the network")] int chainId,
        [Description("The contract ABI as a JSON string (optional if contract is verified on-chain)")] string? abiJson = null,
        [Description("Optional JSON array of function arguments")] string? args = null)
    {
        var service = serviceProvider.GetRequiredService<IGasEstimationService>();
        var parsedArgs = ParseArgs(args);
        var result = await service.EstimateContractCallAsync(
            contractAddress, abiJson ?? string.Empty, functionName, chainId, valueInEth: 0, parsedArgs);
        return JsonSerializer.Serialize(result);
    }

    private static object[] ParseArgs(string? argsJson)
    {
        if (string.IsNullOrWhiteSpace(argsJson))
            return Array.Empty<object>();

        var elements = JsonSerializer.Deserialize<JsonElement[]>(argsJson);
        if (elements is null)
            return Array.Empty<object>();

        return elements.Select<JsonElement, object>(e => e.ValueKind switch
        {
            JsonValueKind.String => e.GetString()!,
            JsonValueKind.Number when e.TryGetInt64(out var l) => l,
            JsonValueKind.Number => e.GetDecimal(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => e.GetRawText()
        }).ToArray();
    }
}
