namespace ChainlinkToolkit.Core.Models;

public record WalletInfo(
    int Id,
    string Name,
    string Address,
    bool IsActive,
    DateTime CreatedAt);

public record WalletBalance(
    string Address,
    decimal EthBalance,
    decimal LinkBalance,
    int ChainId,
    DateTime Timestamp);

public record TokenBalance(
    string TokenSymbol,
    string TokenAddress,
    decimal Balance,
    int Decimals);
