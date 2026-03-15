using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IBlockExplorerService
{
    Task<string?> GetContractAbiAsync(string contractAddress, int chainId);
    Task<string?> SubmitVerificationAsync(VerifyContractRequest request, int chainId);
    Task<string?> CheckVerificationStatusAsync(string guid, int chainId);
}
