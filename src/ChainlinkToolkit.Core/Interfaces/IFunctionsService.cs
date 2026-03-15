using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IFunctionsService
{
    Task<FunctionsSendResult> SendRequestAsync(string source, string[] args, ulong subscriptionId, uint gasLimit, int chainId);
    Task<FunctionsResponse> GetResponseAsync(string requestId, int chainId);
    Task<FunctionsSubscriptionInfo> GetSubscriptionAsync(ulong subscriptionId, int chainId);
    Task<ulong> CreateSubscriptionAsync(int chainId);
    Task<TransactionResult> FundSubscriptionAsync(ulong subscriptionId, decimal linkAmount, int chainId);
    Task<TransactionResult> AddConsumerAsync(ulong subscriptionId, string consumerAddress, int chainId);
    Task<TransactionResult> RemoveConsumerAsync(ulong subscriptionId, string consumerAddress, int chainId);
    Task<TransactionResult> CancelSubscriptionAsync(ulong subscriptionId, string receivingAddress, int chainId);
    Task<List<FunctionsSubscriptionInfo>> DiscoverSubscriptionsByOwnerAsync(string ownerAddress, int chainId);
    Task<List<FunctionsSubscriptionInfo>> DiscoverSubscriptionsForOwnersAsync(IReadOnlyList<string> ownerAddresses, int chainId);
    Task<bool> IsAllowlistedAsync(string walletAddress, int chainId);
}
