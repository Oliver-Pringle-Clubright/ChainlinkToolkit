using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IWalletService
{
    Task<IReadOnlyList<WalletInfo>> ListWalletsAsync();
    Task<WalletInfo> CreateWalletAsync(string name, string? password = null);
    Task<WalletInfo> ImportWalletAsync(string name, string privateKey, string? password = null);
    Task<WalletBalance> GetBalanceAsync(string address, int chainId);
    Task<TokenBalance> GetTokenBalanceAsync(string walletAddress, string tokenAddress, int chainId);
    Task<TransactionResult> SendTransactionAsync(string toAddress, decimal ethAmount, int chainId);
    Task<TransactionResult> SendTokenAsync(string tokenAddress, string toAddress, decimal amount, int chainId);
    Task SetActiveWalletAsync(int walletId);
    Task<WalletInfo?> GetActiveWalletAsync();

    /// <summary>
    /// Returns the active wallet's address and decrypted private key for transaction signing.
    /// </summary>
    Task<(string Address, string PrivateKey)> GetActiveWalletKeyAsync();
}
