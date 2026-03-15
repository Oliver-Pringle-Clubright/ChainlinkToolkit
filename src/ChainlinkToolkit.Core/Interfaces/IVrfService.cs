using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IVrfService
{
    Task<VrfSubscriptionInfo> GetSubscriptionAsync(string subscriptionId, int chainId);
    Task<string> CreateSubscriptionAsync(int chainId);
    Task<TransactionResult> FundSubscriptionAsync(string subscriptionId, decimal linkAmount, int chainId);
    Task<TransactionResult> FundSubscriptionWithNativeAsync(string subscriptionId, decimal nativeAmount, int chainId);
    Task<TransactionResult> AddConsumerAsync(string subscriptionId, string consumerAddress, int chainId);
    Task<TransactionResult> RemoveConsumerAsync(string subscriptionId, string consumerAddress, int chainId);
    Task<VrfRequestResult> RequestRandomnessAsync(string subscriptionId, string keyHash, uint numWords, uint callbackGasLimit, int chainId);
    Task<List<VrfSubscriptionInfo>> DiscoverSubscriptionsByOwnerAsync(string ownerAddress, int chainId);
    Task<List<VrfSubscriptionInfo>> DiscoverSubscriptionsForOwnersAsync(IReadOnlyList<string> ownerAddresses, int chainId);
    Task<TransactionResult> CancelSubscriptionAsync(string subscriptionId, string receivingAddress, int chainId);
    Task<List<VrfConsumerDetail>> GetConsumerDetailsAsync(string subscriptionId, List<string> consumers, int chainId);
}
