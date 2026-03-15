namespace ChainlinkToolkit.Core.Configuration;

public class NetworkConfig
{
    public required string Name { get; set; }
    public required int ChainId { get; set; }
    public required string RpcUrl { get; set; }
    public string? WssUrl { get; set; }
    public bool IsTestnet { get; set; }
    public string? ExplorerUrl { get; set; }
    public ulong CcipChainSelector { get; set; }

    // Chainlink contract addresses
    public string? LinkTokenAddress { get; set; }
    public string? VrfCoordinatorAddress { get; set; }
    public string? AutomationRegistryAddress { get; set; }
    public string? AutomationRegistrarAddress { get; set; }
    public string? CcipRouterAddress { get; set; }
    public string? FunctionsRouterAddress { get; set; }
    public string? FunctionsDonId { get; set; }
    public string? DataStreamsVerifierAddress { get; set; }

    // Block explorer API
    public string? BlockExplorerApiUrl { get; set; }
    public string? BlockExplorerApiKey { get; set; }
    public string NativeCurrencySymbol { get; set; } = "ETH";
    public string NativeCurrencyName { get; set; } = "Ether";
    public Dictionary<string, string> CustomContracts { get; set; } = new();

    // Common price feed addresses
    public Dictionary<string, string> PriceFeeds { get; set; } = new();

    // Token maps: symbol → address
    public Dictionary<string, string> Tokens { get; set; } = new();

    public string? GetTokenAddress(string symbol) =>
        Tokens.TryGetValue(symbol.ToUpperInvariant(), out var addr) ? addr : null;

    public string? GetPriceFeedAddress(string pair) =>
        PriceFeeds.TryGetValue(pair.ToUpperInvariant(), out var addr) ? addr : null;
}
