namespace ChainlinkToolkit.Core.Models;

public record SubgraphQueryResult(
    string RawJson,
    bool Success,
    string? Error);

public record SubgraphEndpoint(
    string Name,
    string Url,
    string Description,
    int? ChainId);

public record SubgraphHealth(
    string SubgraphUrl,
    bool Synced,
    long LatestBlock,
    long ChainHeadBlock,
    string? Error);
