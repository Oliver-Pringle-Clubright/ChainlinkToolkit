using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface ISubgraphService
{
    Task<SubgraphQueryResult> QueryAsync(string subgraphUrl, string graphqlQuery, Dictionary<string, object>? variables = null);
    Task<List<SubgraphEndpoint>> ListKnownEndpointsAsync();
    Task<SubgraphHealth> GetHealthAsync(string subgraphUrl);
}
