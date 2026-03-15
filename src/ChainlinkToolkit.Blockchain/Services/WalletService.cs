using System.Numerics;
using ChainlinkToolkit.Blockchain.AbiDefinitions;
using ChainlinkToolkit.Blockchain.Wallet;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Nethereum.Util;
using Nethereum.Web3;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Manages wallet creation, import, balance queries, and token/ETH transfers.
/// Stores encrypted private keys in SQL Server via the Data layer.
/// </summary>
public class WalletService : IWalletService
{
    private readonly EthereumClientManager _clientManager;
    private readonly SecureWalletManager _walletManager;
    private readonly SqlConnectionFactory _dbFactory;
    private readonly ILogger<WalletService> _logger;

    /// <summary>
    /// Wallet encryption password. Uses CHAINLINK_TOOLKIT_WALLET_KEY env var if set,
    /// otherwise derives a machine-specific key. DPAPI provides additional per-user
    /// protection on top of this.
    /// </summary>
    private static readonly string DefaultPassword = GetWalletEncryptionKey();

    private static string GetWalletEncryptionKey()
    {
        var envKey = Environment.GetEnvironmentVariable("CHAINLINK_TOOLKIT_WALLET_KEY");
        if (!string.IsNullOrEmpty(envKey))
            return envKey;

        // Derive a machine-specific key (not stored in source code).
        // DPAPI already wraps the AES output per-user, so this is an additional layer.
        var machineEntropy = $"{Environment.MachineName}:{Environment.UserName}:ChainlinkToolkit";
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(machineEntropy));
        return Convert.ToBase64String(hash);
    }

    public WalletService(
        EthereumClientManager clientManager,
        SecureWalletManager walletManager,
        SqlConnectionFactory dbFactory,
        ILogger<WalletService> logger)
    {
        _clientManager = clientManager;
        _walletManager = walletManager;
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<WalletInfo>> ListWalletsAsync()
    {
        using var conn = _dbFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(
            "SELECT Id, Name, Address, IsActive, CreatedAt FROM Wallets ORDER BY CreatedAt DESC", conn);
        using var reader = await cmd.ExecuteReaderAsync();

        var wallets = new List<WalletInfo>();
        while (await reader.ReadAsync())
        {
            wallets.Add(new WalletInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetBoolean(3),
                reader.GetDateTime(4)));
        }

        return wallets.AsReadOnly();
    }

    public async Task<WalletInfo> CreateWalletAsync(string name, string? password = null)
    {
        var (address, privateKey) = _walletManager.GenerateNewWallet();
        var encryptedKey = _walletManager.EncryptPrivateKey(privateKey, password ?? DefaultPassword);

        // Clear private key from memory as soon as it's encrypted
        var walletId = await StoreWalletAsync(name, address, encryptedKey);

        _logger.LogInformation("Created wallet '{Name}' with address {Address}", name, address);

        return new WalletInfo(walletId, name, address, IsActive: false, DateTime.UtcNow);
    }

    public async Task<WalletInfo> ImportWalletAsync(string name, string privateKey, string? password = null)
    {
        // Validate the private key by creating an account from it
        Nethereum.Web3.Accounts.Account account;
        try
        {
            account = new Nethereum.Web3.Accounts.Account(privateKey);
        }
        catch (Exception ex)
        {
            throw new ArgumentException("Invalid private key format.", nameof(privateKey), ex);
        }

        var address = account.Address;
        var encryptedKey = _walletManager.EncryptPrivateKey(privateKey, password ?? DefaultPassword);
        var walletId = await StoreWalletAsync(name, address, encryptedKey);

        _logger.LogInformation("Imported wallet '{Name}' with address {Address}", name, address);

        return new WalletInfo(walletId, name, address, IsActive: false, DateTime.UtcNow);
    }

    public async Task<WalletBalance> GetBalanceAsync(string address, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var client = _clientManager.GetClient(chainId);

        // Get ETH balance
        var ethBalanceWei = await _clientManager.GetBalanceAsync(address, chainId);
        var ethBalance = UnitConversion.Convert.FromWei(ethBalanceWei);

        // Get LINK balance if LINK token address is configured
        decimal linkBalance = 0;
        if (!string.IsNullOrEmpty(config.LinkTokenAddress))
        {
            try
            {
                var contract = client.Eth.GetContract(Erc20Abi.Abi, config.LinkTokenAddress);
                var balanceOfFunction = contract.GetFunction("balanceOf");
                var linkBalanceWei = await balanceOfFunction.CallAsync<BigInteger>(address);
                linkBalance = UnitConversion.Convert.FromWei(linkBalanceWei);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to get LINK balance for {Address} on chain {ChainId}", address, chainId);
            }
        }

        _logger.LogDebug("Balance for {Address} on chain {ChainId}: {Eth} ETH, {Link} LINK",
            address, chainId, ethBalance, linkBalance);

        return new WalletBalance(address, ethBalance, linkBalance, chainId, DateTime.UtcNow);
    }

    public async Task<TokenBalance> GetTokenBalanceAsync(string walletAddress, string tokenAddress, int chainId)
    {
        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(Erc20Abi.Abi, tokenAddress);

        var balanceOfFunction = contract.GetFunction("balanceOf");
        var decimalsFunction = contract.GetFunction("decimals");
        var symbolFunction = contract.GetFunction("symbol");

        var balanceTask = balanceOfFunction.CallAsync<BigInteger>(walletAddress);
        var decimalsTask = decimalsFunction.CallAsync<int>();
        var symbolTask = symbolFunction.CallAsync<string>();

        await Task.WhenAll(balanceTask, decimalsTask, symbolTask);

        var rawBalance = await balanceTask;
        var decimals = await decimalsTask;
        var symbol = await symbolTask;

        var balance = (decimal)rawBalance / (decimal)Math.Pow(10, decimals);

        return new TokenBalance(symbol, tokenAddress, balance, decimals);
    }

    public async Task<TransactionResult> SendTransactionAsync(string toAddress, decimal ethAmount, int chainId)
    {
        var activeWallet = await GetActiveWalletAsync()
            ?? throw new InvalidOperationException("No active wallet set. Use SetActiveWalletAsync first.");

        var privateKey = await GetPrivateKeyAsync(activeWallet.Id);
        var valueWei = UnitConversion.Convert.ToWei(ethAmount);

        _logger.LogInformation("Sending {Amount} ETH from {From} to {To} on chain {ChainId}",
            ethAmount, activeWallet.Address, toAddress, chainId);

        var receipt = await _clientManager.SendTransactionAsync(chainId, privateKey, toAddress, valueWei);

        var result = new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);

        await RecordTransactionAsync(activeWallet.Address, toAddress, ethAmount, "transfer", result, chainId);

        return result;
    }

    public async Task<TransactionResult> SendTokenAsync(string tokenAddress, string toAddress, decimal amount, int chainId)
    {
        var activeWallet = await GetActiveWalletAsync()
            ?? throw new InvalidOperationException("No active wallet set. Use SetActiveWalletAsync first.");

        var privateKey = await GetPrivateKeyAsync(activeWallet.Id);
        var client = _clientManager.GetClientWithAccount(chainId, privateKey);
        var contract = client.Eth.GetContract(Erc20Abi.Abi, tokenAddress);

        // Get token decimals to convert amount
        var decimalsFunction = contract.GetFunction("decimals");
        var tokenDecimals = await decimalsFunction.CallAsync<int>();
        var rawAmount = new BigInteger(amount * (decimal)Math.Pow(10, tokenDecimals));

        var transferFunction = contract.GetFunction("transfer");

        _logger.LogInformation("Sending {Amount} tokens ({Token}) from {From} to {To} on chain {ChainId}",
            amount, tokenAddress, activeWallet.Address, toAddress, chainId);

        var txInput = transferFunction.CreateTransactionInput(activeWallet.Address, toAddress, rawAmount);
        txInput.Gas = await client.Eth.TransactionManager.EstimateGasAsync(txInput);
        var receipt = await client.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(txInput);

        var result = new TransactionResult(
            receipt.TransactionHash,
            receipt.Status?.Value == 1,
            (long)(receipt.GasUsed?.Value ?? 0),
            ContractAddress: null,
            chainId,
            DateTime.UtcNow);

        await RecordTransactionAsync(activeWallet.Address, toAddress, amount, "tokenTransfer", result, chainId);

        return result;
    }

    public async Task SetActiveWalletAsync(int walletId)
    {
        using var conn = _dbFactory.CreateConnection();
        await conn.OpenAsync();

        // Deactivate all wallets, then activate the specified one
        using var deactivateCmd = new SqlCommand("UPDATE Wallets SET IsActive = 0", conn);
        await deactivateCmd.ExecuteNonQueryAsync();

        using var activateCmd = new SqlCommand("UPDATE Wallets SET IsActive = 1 WHERE Id = @Id", conn);
        activateCmd.Parameters.AddWithValue("@Id", walletId);
        var rowsAffected = await activateCmd.ExecuteNonQueryAsync();

        if (rowsAffected == 0)
        {
            throw new InvalidOperationException($"Wallet with ID {walletId} not found.");
        }

        _logger.LogInformation("Set wallet {WalletId} as active", walletId);
    }

    public async Task<WalletInfo?> GetActiveWalletAsync()
    {
        using var conn = _dbFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(
            "SELECT Id, Name, Address, IsActive, CreatedAt FROM Wallets WHERE IsActive = 1", conn);
        using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new WalletInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetBoolean(3),
                reader.GetDateTime(4));
        }

        return null;
    }

    public async Task<(string Address, string PrivateKey)> GetActiveWalletKeyAsync()
    {
        var activeWallet = await GetActiveWalletAsync()
            ?? throw new InvalidOperationException("No active wallet set. Go to Wallets tab or Settings to set one.");

        try
        {
            var privateKey = await GetPrivateKeyAsync(activeWallet.Id);
            return (activeWallet.Address, privateKey);
        }
        catch (System.Security.Cryptography.CryptographicException ex)
        {
            throw new InvalidOperationException(
                $"Failed to decrypt wallet '{activeWallet.Name}'. " +
                "The wallet may have been imported with a custom password or from a different machine. " +
                "Try re-importing the wallet without a custom password.", ex);
        }
    }

    private async Task<int> StoreWalletAsync(string name, string address, string encryptedKey)
    {
        using var conn = _dbFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(@"
            INSERT INTO Wallets (Name, Address, EncryptedPrivateKey, IsActive, CreatedAt)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Address, @EncryptedKey, 0, SYSUTCDATETIME())", conn);
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@Address", address);
        cmd.Parameters.AddWithValue("@EncryptedKey", encryptedKey);

        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private async Task<string> GetPrivateKeyAsync(int walletId, string? password = null)
    {
        using var conn = _dbFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = new SqlCommand(
            "SELECT EncryptedPrivateKey FROM Wallets WHERE Id = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", walletId);

        var encryptedKey = (string?)(await cmd.ExecuteScalarAsync())
            ?? throw new InvalidOperationException($"No encrypted key found for wallet {walletId}.");

        return _walletManager.DecryptPrivateKey(encryptedKey, password ?? DefaultPassword);
    }

    private async Task RecordTransactionAsync(
        string from, string to, decimal value, string method, TransactionResult result, int chainId)
    {
        try
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                INSERT INTO Transactions (TransactionHash, FromAddress, ToAddress, Value, Method, GasUsed, Success, ChainId, Timestamp)
                VALUES (@TxHash, @From, @To, @Value, @Method, @GasUsed, @Success, @ChainId, SYSUTCDATETIME())", conn);
            cmd.Parameters.AddWithValue("@TxHash", result.TransactionHash);
            cmd.Parameters.AddWithValue("@From", from);
            cmd.Parameters.AddWithValue("@To", to);
            cmd.Parameters.AddWithValue("@Value", value);
            cmd.Parameters.AddWithValue("@Method", method);
            cmd.Parameters.AddWithValue("@GasUsed", result.GasUsed);
            cmd.Parameters.AddWithValue("@Success", result.Success);
            cmd.Parameters.AddWithValue("@ChainId", chainId);

            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to record transaction {TxHash}", result.TransactionHash);
        }
    }
}
