using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class SubgraphTools
{
    [McpServerTool, Description("Execute a GraphQL query against a Chainlink subgraph endpoint. Returns the raw JSON response from the subgraph.")]
    public static async Task<string> query_subgraph(
        IServiceProvider serviceProvider,
        [Description("The full URL of the subgraph endpoint to query")] string subgraphUrl,
        [Description("The GraphQL query string to execute")] string graphqlQuery,
        [Description("Optional JSON string of variables to pass with the query (e.g. '{\"first\": 10}')")] string? variablesJson = null)
    {
        var service = serviceProvider.GetRequiredService<ISubgraphService>();

        Dictionary<string, object>? variables = null;
        if (!string.IsNullOrWhiteSpace(variablesJson))
        {
            variables = JsonSerializer.Deserialize<Dictionary<string, object>>(variablesJson);
        }

        var result = await service.QueryAsync(subgraphUrl, graphqlQuery, variables);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("List all known Chainlink subgraph endpoints across supported networks (Ethereum, Polygon, Arbitrum, Avalanche, Base, Optimism).")]
    public static async Task<string> list_subgraph_endpoints(
        IServiceProvider serviceProvider)
    {
        var service = serviceProvider.GetRequiredService<ISubgraphService>();
        var endpoints = await service.ListKnownEndpointsAsync();
        return JsonSerializer.Serialize(endpoints);
    }

    [McpServerTool, Description("Check the indexing health and sync status of a Chainlink subgraph. Returns the latest indexed block number and whether the subgraph has indexing errors.")]
    public static async Task<string> get_subgraph_health(
        IServiceProvider serviceProvider,
        [Description("The full URL of the subgraph endpoint to check")] string subgraphUrl)
    {
        var service = serviceProvider.GetRequiredService<ISubgraphService>();
        var health = await service.GetHealthAsync(subgraphUrl);
        return JsonSerializer.Serialize(health);
    }
}
