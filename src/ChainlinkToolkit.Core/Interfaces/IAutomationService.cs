using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IAutomationService
{
    Task<UpkeepRegistrationResult> RegisterUpkeepAsync(string name, string targetAddress, uint gasLimit, decimal linkFunding, byte[] checkData, int chainId);
    Task<UpkeepInfo> GetUpkeepAsync(string upkeepId, int chainId);
    Task<TransactionResult> FundUpkeepAsync(string upkeepId, decimal linkAmount, int chainId);
    Task<TransactionResult> PauseUpkeepAsync(string upkeepId, int chainId);
    Task<TransactionResult> UnpauseUpkeepAsync(string upkeepId, int chainId);
    Task<TransactionResult> CancelUpkeepAsync(string upkeepId, int chainId);
    Task<IReadOnlyList<UpkeepInfo>> ListUpkeepsAsync(int chainId);
}
