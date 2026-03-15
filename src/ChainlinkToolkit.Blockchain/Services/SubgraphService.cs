using System.Text;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.Logging;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Queries Chainlink subgraphs via The Graph's GraphQL API, provides a catalogue
/// of known endpoints, and checks subgraph indexing health.
/// </summary>
public class SubgraphService : ISubgraphService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SubgraphService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    // Known Chainlink subgraph endpoints across major networks.
    // The Graph hosted-service URLs follow the pattern:
    //   https://api.thegraph.com/subgraphs/name/<org>/<subgraph-name>
    // The Graph decentralised network (Gateway) URLs follow:
    //   https://gateway.thegraph.com/api/<api-key>/subgraphs/id/<deployment-id>
    // Where no stable public URL is known a placeholder is provided with a note.
    private static readonly List<SubgraphEndpoint> KnownEndpoints = new()
    {
        // ── Ethereum Mainnet (1) ──────────────────────────────────────────
        new SubgraphEndpoint(
            "Chainlink Price Feeds - Ethereum",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-price-feeds",
            "Aggregator proxy and round data for Chainlink price feeds on Ethereum mainnet.",
            ChainId: 1),
        new SubgraphEndpoint(
            "Chainlink VRF - Ethereum",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-vrf",
            "VRF subscription and request data on Ethereum mainnet.",
            ChainId: 1),
        new SubgraphEndpoint(
            "Chainlink Automation - Ethereum",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-automation",
            "Keeper / Automation upkeep registrations and performed events on Ethereum mainnet.",
            ChainId: 1),

        // ── Polygon (137) ─────────────────────────────────────────────────
        new SubgraphEndpoint(
            "Chainlink Price Feeds - Polygon",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-price-feeds-polygon",
            "Aggregator proxy and round data for Chainlink price feeds on Polygon.",
            ChainId: 137),
        new SubgraphEndpoint(
            "Chainlink VRF - Polygon",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-vrf-polygon",
            "VRF subscription and request data on Polygon.",
            ChainId: 137),
        new SubgraphEndpoint(
            "Chainlink Automation - Polygon",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-automation-polygon",
            "Keeper / Automation upkeep data on Polygon.",
            ChainId: 137),

        // ── Arbitrum One (42161) ──────────────────────────────────────────
        new SubgraphEndpoint(
            "Chainlink Price Feeds - Arbitrum",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-price-feeds-arbitrum",
            "Aggregator proxy and round data for Chainlink price feeds on Arbitrum One.",
            ChainId: 42161),
        new SubgraphEndpoint(
            "Chainlink VRF - Arbitrum",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-vrf-arbitrum",
            "VRF subscription and request data on Arbitrum One.",
            ChainId: 42161),
        new SubgraphEndpoint(
            "Chainlink Automation - Arbitrum",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-automation-arbitrum",
            "Keeper / Automation upkeep data on Arbitrum One.",
            ChainId: 42161),

        // ── Avalanche C-Chain (43114) ─────────────────────────────────────
        new SubgraphEndpoint(
            "Chainlink Price Feeds - Avalanche",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-price-feeds-avalanche",
            "Aggregator proxy and round data for Chainlink price feeds on Avalanche C-Chain.",
            ChainId: 43114),
        new SubgraphEndpoint(
            "Chainlink VRF - Avalanche",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-vrf-avalanche",
            "VRF subscription and request data on Avalanche C-Chain. (Placeholder URL -- verify availability.)",
            ChainId: 43114),
        new SubgraphEndpoint(
            "Chainlink Automation - Avalanche",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-automation-avalanche",
            "Keeper / Automation upkeep data on Avalanche C-Chain. (Placeholder URL -- verify availability.)",
            ChainId: 43114),

        // ── Base (8453) ───────────────────────────────────────────────────
        new SubgraphEndpoint(
            "Chainlink Price Feeds - Base",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-price-feeds-base",
            "Aggregator proxy and round data for Chainlink price feeds on Base. (Placeholder URL -- verify availability.)",
            ChainId: 8453),
        new SubgraphEndpoint(
            "Chainlink VRF - Base",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-vrf-base",
            "VRF subscription and request data on Base. (Placeholder URL -- verify availability.)",
            ChainId: 8453),
        new SubgraphEndpoint(
            "Chainlink Automation - Base",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-automation-base",
            "Keeper / Automation upkeep data on Base. (Placeholder URL -- verify availability.)",
            ChainId: 8453),

        // ── Optimism (10) ─────────────────────────────────────────────────
        new SubgraphEndpoint(
            "Chainlink Price Feeds - Optimism",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-price-feeds-optimism",
            "Aggregator proxy and round data for Chainlink price feeds on Optimism.",
            ChainId: 10),
        new SubgraphEndpoint(
            "Chainlink VRF - Optimism",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-vrf-optimism",
            "VRF subscription and request data on Optimism. (Placeholder URL -- verify availability.)",
            ChainId: 10),
        new SubgraphEndpoint(
            "Chainlink Automation - Optimism",
            "https://api.thegraph.com/subgraphs/name/chainlink/chainlink-automation-optimism",
            "Keeper / Automation upkeep data on Optimism. (Placeholder URL -- verify availability.)",
            ChainId: 10),
    };

    public SubgraphService(HttpClient httpClient, ILogger<SubgraphService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<SubgraphQueryResult> QueryAsync(
        string subgraphUrl,
        string graphqlQuery,
        Dictionary<string, object>? variables = null)
    {
        _logger.LogInformation("Querying subgraph at {Url}", subgraphUrl);

        try
        {
            var payload = new Dictionary<string, object?> { ["query"] = graphqlQuery };
            if (variables is { Count: > 0 })
                payload["variables"] = variables;

            var json = JsonSerializer.Serialize(payload, JsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(subgraphUrl, content);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Subgraph query failed with HTTP {StatusCode}: {Body}",
                    (int)response.StatusCode, errorBody);

                return new SubgraphQueryResult(
                    RawJson: errorBody,
                    Success: false,
                    Error: $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}");
            }

            var responseJson = await response.Content.ReadAsStringAsync();

            // Check for GraphQL-level errors in the response body
            using var doc = JsonDocument.Parse(responseJson);
            if (doc.RootElement.TryGetProperty("errors", out var errorsElement) &&
                errorsElement.ValueKind == JsonValueKind.Array &&
                errorsElement.GetArrayLength() > 0)
            {
                var firstError = errorsElement[0].TryGetProperty("message", out var msgProp)
                    ? msgProp.GetString()
                    : "Unknown GraphQL error";

                _logger.LogWarning("Subgraph returned GraphQL errors: {Error}", firstError);

                return new SubgraphQueryResult(
                    RawJson: responseJson,
                    Success: false,
                    Error: firstError);
            }

            _logger.LogInformation("Subgraph query succeeded");
            return new SubgraphQueryResult(RawJson: responseJson, Success: true, Error: null);
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("Subgraph query to {Url} timed out", subgraphUrl);
            return new SubgraphQueryResult(
                RawJson: string.Empty,
                Success: false,
                Error: "Request timed out");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error querying subgraph at {Url}", subgraphUrl);
            return new SubgraphQueryResult(
                RawJson: string.Empty,
                Success: false,
                Error: $"HTTP request error: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error querying subgraph at {Url}", subgraphUrl);
            return new SubgraphQueryResult(
                RawJson: string.Empty,
                Success: false,
                Error: $"Unexpected error: {ex.Message}");
        }
    }

    public Task<List<SubgraphEndpoint>> ListKnownEndpointsAsync()
    {
        _logger.LogInformation("Returning {Count} known Chainlink subgraph endpoints", KnownEndpoints.Count);
        return Task.FromResult(new List<SubgraphEndpoint>(KnownEndpoints));
    }

    public async Task<SubgraphHealth> GetHealthAsync(string subgraphUrl)
    {
        _logger.LogInformation("Checking health of subgraph at {Url}", subgraphUrl);

        const string healthQuery = "{ _meta { block { number hash } hasIndexingErrors } }";

        var result = await QueryAsync(subgraphUrl, healthQuery);

        if (!result.Success)
        {
            return new SubgraphHealth(
                SubgraphUrl: subgraphUrl,
                Synced: false,
                LatestBlock: 0,
                ChainHeadBlock: 0,
                Error: result.Error ?? "Failed to query subgraph health");
        }

        try
        {
            using var doc = JsonDocument.Parse(result.RawJson);
            var data = doc.RootElement.GetProperty("data");
            var meta = data.GetProperty("_meta");
            var block = meta.GetProperty("block");

            var blockNumber = block.GetProperty("number").GetInt64();
            var hasIndexingErrors = meta.GetProperty("hasIndexingErrors").GetBoolean();

            // The _meta query does not directly expose the chain head block.
            // We report 0 and let the caller compare externally if needed.
            // A non-zero block number with no indexing errors is considered synced.
            var synced = blockNumber > 0 && !hasIndexingErrors;

            _logger.LogInformation(
                "Subgraph health: block={Block}, indexingErrors={Errors}, synced={Synced}",
                blockNumber, hasIndexingErrors, synced);

            return new SubgraphHealth(
                SubgraphUrl: subgraphUrl,
                Synced: synced,
                LatestBlock: blockNumber,
                ChainHeadBlock: 0,
                Error: hasIndexingErrors ? "Subgraph has indexing errors" : null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse subgraph health response");
            return new SubgraphHealth(
                SubgraphUrl: subgraphUrl,
                Synced: false,
                LatestBlock: 0,
                ChainHeadBlock: 0,
                Error: $"Failed to parse health response: {ex.Message}");
        }
    }
}
