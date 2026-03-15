using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IGasEstimationService
{
    Task<GasEstimation> EstimateContractCallAsync(
        string contractAddress, string abi, string functionName, int chainId,
        decimal valueInEth = 0, params object[] args);
}
