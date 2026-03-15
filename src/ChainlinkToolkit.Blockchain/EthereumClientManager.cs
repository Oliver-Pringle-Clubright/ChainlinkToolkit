using System.Collections.Concurrent;
using System.Numerics;
using ChainlinkToolkit.Core.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nethereum.Hex.HexTypes;
using Nethereum.RPC.Eth.DTOs;
using Nethereum.Web3;
using Nethereum.Web3.Accounts;

namespace ChainlinkToolkit.Blockchain;

/// <summary>
/// Manages a pool of Nethereum Web3 clients keyed by chain ID, with lazy initialization
/// and per-chain nonce management.
/// </summary>
public class EthereumClientManager
{
    private readonly ToolkitSettings _settings;
    private readonly ILogger<EthereumClientManager> _logger;
    private readonly RpcRateLimiter _rateLimiter;
    private readonly RpcRetryPolicy _retryPolicy;
    private readonly ConcurrentDictionary<int, Web3> _clients = new();
    private readonly ConcurrentDictionary<int, SemaphoreSlim> _nonceLocks = new();

    public EthereumClientManager(IOptions<ToolkitSettings> settings, ILogger<EthereumClientManager> logger, RpcRateLimiter rateLimiter, RpcRetryPolicy retryPolicy)
    {
        _settings = settings.Value;
        _logger = logger;
        _rateLimiter = rateLimiter;
        _retryPolicy = retryPolicy;
    }

    /// <summary>
    /// Gets or lazily creates a read-only Web3 client for the specified chain.
    /// </summary>
    public Web3 GetClient(int chainId)
    {
        return _clients.GetOrAdd(chainId, id =>
        {
            var config = GetNetworkConfigOrThrow(id);
            _logger.LogInformation("Creating Web3 client for chain {ChainId} ({Name}) at {RpcUrl}",
                id, config.Name, config.RpcUrl);
            return new Web3(config.RpcUrl);
        });
    }

    /// <summary>
    /// Creates a Web3 client authenticated with the given private key for signing transactions.
    /// </summary>
    public Web3 GetClientWithAccount(int chainId, string privateKey)
    {
        var config = GetNetworkConfigOrThrow(chainId);
        var account = new Account(privateKey, chainId);
        _logger.LogDebug("Creating authenticated Web3 client for chain {ChainId} with account {Address}",
            chainId, account.Address);
        return new Web3(account, config.RpcUrl);
    }

    /// <summary>
    /// Executes an RPC call with rate limiting for the specified chain.
    /// Acquires a rate-limit permit before invoking the delegate and releases it afterward.
    /// </summary>
    public async Task<T> ExecuteRpcAsync<T>(int chainId, Func<Web3, Task<T>> rpcCall)
    {
        var config = GetNetworkConfigOrThrow(chainId);
        var client = GetClient(chainId);

        return await _retryPolicy.ExecuteAsync(config.RpcUrl, async () =>
        {
            using var permit = await _rateLimiter.AcquireAsync(config.RpcUrl);
            return await rpcCall(client);
        });
    }

    /// <summary>
    /// Executes an RPC call (non-generic) with rate limiting for the specified chain.
    /// </summary>
    public async Task ExecuteRpcAsync(int chainId, Func<Web3, Task> rpcCall)
    {
        var config = GetNetworkConfigOrThrow(chainId);
        var client = GetClient(chainId);

        await _retryPolicy.ExecuteAsync(config.RpcUrl, async () =>
        {
            using var permit = await _rateLimiter.AcquireAsync(config.RpcUrl);
            await rpcCall(client);
        });
    }

    /// <summary>
    /// Gets the current block number for the specified chain.
    /// </summary>
    public async Task<long> GetBlockNumberAsync(int chainId)
    {
        return await ExecuteRpcAsync(chainId, async client =>
        {
            var blockNumber = await client.Eth.Blocks.GetBlockNumber.SendRequestAsync();
            return (long)blockNumber.Value;
        });
    }

    /// <summary>
    /// Gets the native token (ETH) balance for an address on the specified chain.
    /// </summary>
    public async Task<BigInteger> GetBalanceAsync(string address, int chainId)
    {
        return await ExecuteRpcAsync(chainId, async client =>
        {
            var balance = await client.Eth.GetBalance.SendRequestAsync(address);
            return balance.Value;
        });
    }

    /// <summary>
    /// Gets the current gas price in wei for the specified chain.
    /// </summary>
    public async Task<BigInteger> GetGasPriceAsync(int chainId)
    {
        return await ExecuteRpcAsync(chainId, async client =>
        {
            var gasPrice = await client.Eth.GasPrice.SendRequestAsync();
            return gasPrice.Value;
        });
    }

    /// <summary>
    /// Sends a transaction using nonce-managed locking to prevent nonce collisions.
    /// </summary>
    public async Task<TransactionReceipt> SendTransactionAsync(
        int chainId,
        string privateKey,
        string toAddress,
        BigInteger valueInWei,
        string? data = null)
    {
        var nonceLock = _nonceLocks.GetOrAdd(chainId, _ => new SemaphoreSlim(1, 1));
        await nonceLock.WaitAsync();
        try
        {
            var client = GetClientWithAccount(chainId, privateKey);
            var txInput = new TransactionInput
            {
                To = toAddress,
                Value = new HexBigInteger(valueInWei),
                From = client.TransactionManager.Account.Address
            };

            if (!string.IsNullOrEmpty(data))
            {
                txInput.Data = data;
            }

            _logger.LogInformation("Sending transaction on chain {ChainId}: {From} -> {To}, value={Value}",
                chainId, txInput.From, toAddress, valueInWei);

            var receipt = await client.Eth.TransactionManager
                .SendTransactionAndWaitForReceiptAsync(txInput);

            _logger.LogInformation("Transaction confirmed: {TxHash}, gas used: {GasUsed}",
                receipt.TransactionHash, receipt.GasUsed?.Value);

            return receipt;
        }
        finally
        {
            nonceLock.Release();
        }
    }

    /// <summary>
    /// Calls a read-only contract function (no gas, no state change).
    /// </summary>
    public async Task<TResult> CallContractFunctionAsync<TResult>(
        int chainId,
        string contractAddress,
        string abi,
        string functionName,
        params object[] functionInput)
    {
        return await ExecuteRpcAsync(chainId, async client =>
        {
            var contract = client.Eth.GetContract(abi, contractAddress);
            var function = contract.GetFunction(functionName);
            return await function.CallAsync<TResult>(functionInput);
        });
    }

    /// <summary>
    /// Deploys a contract and returns the transaction receipt containing the contract address.
    /// </summary>
    public async Task<TransactionReceipt> DeployContractAsync(
        int chainId,
        string privateKey,
        string abi,
        string bytecode,
        params object[] constructorArgs)
    {
        var nonceLock = _nonceLocks.GetOrAdd(chainId, _ => new SemaphoreSlim(1, 1));
        await nonceLock.WaitAsync();
        try
        {
            var client = GetClientWithAccount(chainId, privateKey);

            _logger.LogInformation("Deploying contract on chain {ChainId}", chainId);

            var receipt = await client.Eth.DeployContract.SendRequestAndWaitForReceiptAsync(
                abi, bytecode, client.TransactionManager.Account.Address,
                new HexBigInteger(3000000), // gas limit
                null, // value
                constructorArgs);

            _logger.LogInformation("Contract deployed at {Address}, tx: {TxHash}",
                receipt.ContractAddress, receipt.TransactionHash);

            return receipt;
        }
        finally
        {
            nonceLock.Release();
        }
    }

    /// <summary>
    /// Returns the NetworkConfig for a given chain, or throws if not configured.
    /// </summary>
    public NetworkConfig GetNetworkConfigOrThrow(int chainId)
    {
        var config = _settings.Networks.Values.FirstOrDefault(n => n.ChainId == chainId);
        if (config is null)
        {
            throw new InvalidOperationException(
                $"No network configuration found for chain ID {chainId}. " +
                $"Available chains: {string.Join(", ", _settings.Networks.Values.Select(n => $"{n.Name} ({n.ChainId})"))}");
        }
        return config;
    }

    /// <summary>
    /// Returns the NetworkConfig for a given chain, or null if not configured.
    /// </summary>
    public NetworkConfig? GetNetworkConfig(int chainId)
    {
        return _settings.Networks.Values.FirstOrDefault(n => n.ChainId == chainId);
    }

    /// <summary>
    /// Acquires the nonce lock for a chain, allowing the caller to perform multiple
    /// operations atomically with respect to nonce management.
    /// </summary>
    public async Task<IDisposable> AcquireNonceLockAsync(int chainId)
    {
        var nonceLock = _nonceLocks.GetOrAdd(chainId, _ => new SemaphoreSlim(1, 1));
        await nonceLock.WaitAsync();
        return new NonceLockReleaser(nonceLock);
    }

    private sealed class NonceLockReleaser : IDisposable
    {
        private readonly SemaphoreSlim _semaphore;
        private bool _disposed;

        public NonceLockReleaser(SemaphoreSlim semaphore)
        {
            _semaphore = semaphore;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                _semaphore.Release();
            }
        }
    }
}
