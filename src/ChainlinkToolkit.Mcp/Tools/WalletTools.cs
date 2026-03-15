using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class WalletTools
{
    [McpServerTool, Description("List all wallets managed by the toolkit")]
    public static async Task<string> list_wallets(
        IServiceProvider serviceProvider)
    {
        var service = serviceProvider.GetRequiredService<IWalletService>();
        var result = await service.ListWalletsAsync();
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Create a new wallet with the given name and optional password for encryption")]
    public static async Task<string> create_wallet(
        IServiceProvider serviceProvider,
        [Description("A friendly name for the new wallet")] string name,
        [Description("Optional password to encrypt the wallet's private key")] string? password = null)
    {
        var service = serviceProvider.GetRequiredService<IWalletService>();
        var result = await service.CreateWalletAsync(name, password);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the native and LINK token balance for a wallet address on a specific chain")]
    public static async Task<string> get_balance(
        IServiceProvider serviceProvider,
        [Description("The wallet address to check the balance for")] string address,
        [Description("The chain ID of the network to query")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IWalletService>();
        var result = await service.GetBalanceAsync(address, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get the balance of a specific ERC-20 token for a wallet address")]
    public static async Task<string> get_token_balance(
        IServiceProvider serviceProvider,
        [Description("The wallet address to check")] string walletAddress,
        [Description("The ERC-20 token contract address")] string tokenAddress,
        [Description("The chain ID of the network to query")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IWalletService>();
        var result = await service.GetTokenBalanceAsync(walletAddress, tokenAddress, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Send native currency (ETH) to an address on a specific chain")]
    public static async Task<string> send_transaction(
        IServiceProvider serviceProvider,
        [Description("The recipient address")] string toAddress,
        [Description("The amount of native currency to send (in ETH)")] decimal amount,
        [Description("The chain ID of the network to send on")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IWalletService>();
        var result = await service.SendTransactionAsync(toAddress, amount, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Send ERC-20 tokens to an address on a specific chain")]
    public static async Task<string> send_token(
        IServiceProvider serviceProvider,
        [Description("The ERC-20 token contract address")] string tokenAddress,
        [Description("The recipient address")] string toAddress,
        [Description("The amount of tokens to send")] decimal amount,
        [Description("The chain ID of the network to send on")] int chainId)
    {
        var service = serviceProvider.GetRequiredService<IWalletService>();
        var result = await service.SendTokenAsync(tokenAddress, toAddress, amount, chainId);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Set the active wallet by its ID for use in subsequent operations")]
    public static async Task<string> set_active_wallet(
        IServiceProvider serviceProvider,
        [Description("The wallet ID to set as active")] int walletId)
    {
        var service = serviceProvider.GetRequiredService<IWalletService>();
        await service.SetActiveWalletAsync(walletId);
        return JsonSerializer.Serialize(new { success = true, walletId });
    }

    [McpServerTool, Description("Get the currently active wallet")]
    public static async Task<string> get_active_wallet(
        IServiceProvider serviceProvider)
    {
        var service = serviceProvider.GetRequiredService<IWalletService>();
        var result = await service.GetActiveWalletAsync();
        return JsonSerializer.Serialize(result);
    }
}
