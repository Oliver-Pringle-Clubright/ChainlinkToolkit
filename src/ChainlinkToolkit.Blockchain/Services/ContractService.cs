using System.Numerics;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Nethereum.Hex.HexTypes;
using Nethereum.Util;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Provides generic smart contract deployment, function calls, and transaction management.
/// </summary>
public class ContractService : IContractService
{
    private readonly EthereumClientManager _clientManager;
    private readonly SqlConnectionFactory _dbFactory;
    private readonly IWalletService _walletService;
    private readonly ILogger<ContractService> _logger;

    public ContractService(
        EthereumClientManager clientManager,
        SqlConnectionFactory dbFactory,
        IWalletService walletService,
        ILogger<ContractService> logger)
    {
        _clientManager = clientManager;
        _dbFactory = dbFactory;
        _walletService = walletService;
        _logger = logger;
    }

    public async Task<DeploymentResult> DeployContractAsync(
        string abi, string bytecode, int chainId, params object[] constructorArgs)
    {
        var activeWallet = await _walletService.GetActiveWalletKeyAsync();

        _logger.LogInformation("Deploying contract on chain {ChainId}", chainId);

        var receipt = await _clientManager.DeployContractAsync(
            chainId, activeWallet.PrivateKey, abi, bytecode, constructorArgs);

        var contractAddress = receipt.ContractAddress
            ?? throw new InvalidOperationException("Deployment succeeded but no contract address was returned.");

        // Record the deployment transaction
        await RecordTransactionAsync(
            activeWallet.Address,
            contractAddress,
            0,
            "deploy",
            receipt.TransactionHash,
            (long)(receipt.GasUsed?.Value ?? 0),
            receipt.Status?.Value == 1,
            chainId);

        _logger.LogInformation("Contract deployed at {Address} on chain {ChainId}", contractAddress, chainId);

        return new DeploymentResult(contractAddress, receipt.TransactionHash, chainId);
    }

    public async Task<ContractCallResult> CallContractAsync(
        string contractAddress, string abi, string method, int chainId, params object[] args)
    {
        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(abi, contractAddress);
        var function = contract.GetFunction(method);

        _logger.LogDebug("Calling {Method} on contract {Address} on chain {ChainId}",
            method, contractAddress, chainId);

        // Call the function and get a generic result
        // We attempt to determine the result type from the output
        object? result;
        string resultType;

        try
        {
            // Try common return types
            try
            {
                result = await function.CallAsync<BigInteger>(args);
                resultType = "uint256";
            }
            catch
            {
                try
                {
                    result = await function.CallAsync<string>(args);
                    resultType = "string";
                }
                catch
                {
                    try
                    {
                        result = await function.CallAsync<bool>(args);
                        resultType = "bool";
                    }
                    catch
                    {
                        try
                        {
                            result = await function.CallAsync<byte[]>(args);
                            resultType = "bytes";
                        }
                        catch
                        {
                            // Fallback: call with no specific return type
                            result = await function.CallAsync<object>(args);
                            resultType = result?.GetType().Name ?? "void";
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to call {Method} on {Address}", method, contractAddress);
            throw;
        }

        return new ContractCallResult(result, resultType, contractAddress, method);
    }

    public async Task<TransactionResult> SendContractTransactionAsync(
        string contractAddress, string abi, string method, int chainId,
        decimal value = 0, params object[] args)
    {
        var activeWallet = await _walletService.GetActiveWalletKeyAsync();
        var client = _clientManager.GetClientWithAccount(chainId, activeWallet.PrivateKey);
        var contract = client.Eth.GetContract(abi, contractAddress);
        var function = contract.GetFunction(method);

        _logger.LogInformation("Sending transaction {Method} on contract {Address} on chain {ChainId}",
            method, contractAddress, chainId);

        Nethereum.RPC.Eth.DTOs.TransactionReceipt receipt;

        if (value > 0)
        {
            // Nethereum 5.x no longer has an overload that accepts (from, value, args).
            // Build a TransactionInput with the ETH value and send manually.
            var valueWei = UnitConversion.Convert.ToWei(value);
            var txInput = function.CreateTransactionInput(activeWallet.Address, args);
            txInput.Value = new HexBigInteger(valueWei);

            var txHash = await client.Eth.TransactionManager.SendTransactionAsync(txInput);
            receipt = await client.Eth.Transactions.GetTransactionReceipt
                .SendRequestAsync(txHash);

            // Poll until the receipt is available (transaction mined)
            while (receipt == null)
            {
                await Task.Delay(1000);
                receipt = await client.Eth.Transactions.GetTransactionReceipt
                    .SendRequestAsync(txHash);
            }
        }
        else
        {
            var txInput = function.CreateTransactionInput(activeWallet.Address, args);
            txInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(txInput);
            receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(txInput);
        }

        var result = new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);

        await RecordTransactionAsync(
            activeWallet.Address,
            contractAddress,
            value,
            method,
            receipt.TransactionHash,
            result.GasUsed,
            result.Success,
            chainId);

        return result;
    }

    public async Task<TransactionInfo?> GetTransactionReceiptAsync(string txHash, int chainId)
    {
        var client = _clientManager.GetClient(chainId);
        var receipt = await client.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(txHash);

        if (receipt == null)
            return null;

        var tx = await client.Eth.Transactions.GetTransactionByHash.SendRequestAsync(txHash);

        return new TransactionInfo(
            Id: 0,
            receipt.TransactionHash,
            tx?.From ?? string.Empty,
            tx?.To ?? string.Empty,
            tx?.Value != null ? UnitConversion.Convert.FromWei(tx.Value.Value) : 0,
            Method: null,
            (long)(receipt.GasUsed?.Value ?? 0),
            receipt.Status?.Value == 1,
            chainId,
            DateTime.UtcNow);
    }

    public async Task<IReadOnlyList<TransactionInfo>> GetTransactionHistoryAsync(int chainId, int limit = 50)
    {
        using var conn = _dbFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(@"
            SELECT TOP (@Limit) Id, TransactionHash, FromAddress, ToAddress, Value, Method, GasUsed, Success, ChainId, Timestamp
            FROM Transactions
            WHERE ChainId = @ChainId
            ORDER BY Timestamp DESC", conn);
        cmd.Parameters.AddWithValue("@Limit", limit);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();
        var transactions = new List<TransactionInfo>();

        while (await reader.ReadAsync())
        {
            transactions.Add(new TransactionInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetInt64(6),
                reader.GetBoolean(7),
                reader.GetInt32(8),
                reader.GetDateTime(9)));
        }

        return transactions.AsReadOnly();
    }

    private async Task RecordTransactionAsync(
        string from, string to, decimal value, string method,
        string txHash, long gasUsed, bool success, int chainId)
    {
        try
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                INSERT INTO Transactions (TransactionHash, FromAddress, ToAddress, Value, Method, GasUsed, Success, ChainId, Timestamp)
                VALUES (@TxHash, @From, @To, @Value, @Method, @GasUsed, @Success, @ChainId, SYSUTCDATETIME())", conn);
            cmd.Parameters.AddWithValue("@TxHash", txHash);
            cmd.Parameters.AddWithValue("@From", from);
            cmd.Parameters.AddWithValue("@To", to);
            cmd.Parameters.AddWithValue("@Value", value);
            cmd.Parameters.AddWithValue("@Method", method);
            cmd.Parameters.AddWithValue("@GasUsed", gasUsed);
            cmd.Parameters.AddWithValue("@Success", success);
            cmd.Parameters.AddWithValue("@ChainId", chainId);

            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to record transaction {TxHash}", txHash);
        }
    }

}
