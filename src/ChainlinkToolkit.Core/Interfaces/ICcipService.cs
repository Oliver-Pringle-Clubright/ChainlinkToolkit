using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface ICcipService
{
    Task<CcipFeeEstimate> EstimateFeeAsync(int sourceChainId, int destChainId, string receiver, byte[]? data = null);
    Task<CcipSendResult> SendMessageAsync(int sourceChainId, int destChainId, string receiver, byte[] data, bool payInLink = false);
    Task<CcipSendResult> SendMessageWithTokensAsync(int sourceChainId, int destChainId, string receiver, byte[] data, string tokenAddress, decimal amount, bool payInLink = false);
    Task<CcipMessageStatus> GetMessageStatusAsync(string messageId, int sourceChainId, int destChainId);
    Task<bool> CheckLaneAsync(int sourceChainId, int destChainId);
    Task<IReadOnlyList<CcipLane>> ListLanesAsync();
}
