using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface ITransactionSimulationService
{
    Task<TransactionSimulationResult> SimulateCallAsync(
        string contractAddress, string abiJson, string functionName,
        int chainId, decimal valueInEth = 0, params object[] args);

    Task<TransactionSimulationResult> SimulateRawAsync(
        string toAddress, string dataHex, int chainId, decimal valueInEth = 0);
}
