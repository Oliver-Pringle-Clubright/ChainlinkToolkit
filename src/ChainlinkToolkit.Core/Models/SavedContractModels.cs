namespace ChainlinkToolkit.Core.Models;

public record SavedContract(
    int Id,
    string Name,
    string Address,
    int ChainId,
    string Abi,
    DateTime CreatedAt);
