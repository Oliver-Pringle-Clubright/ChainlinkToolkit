using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IContractService
{
    Task<DeploymentResult> DeployContractAsync(string abi, string bytecode, int chainId, params object[] constructorArgs);
    Task<ContractCallResult> CallContractAsync(string contractAddress, string abi, string method, int chainId, params object[] args);
    Task<TransactionResult> SendContractTransactionAsync(string contractAddress, string abi, string method, int chainId, decimal value = 0, params object[] args);
    Task<TransactionInfo?> GetTransactionReceiptAsync(string txHash, int chainId);
    Task<IReadOnlyList<TransactionInfo>> GetTransactionHistoryAsync(int chainId, int limit = 50);
}
