using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IRpcHealthService
{
    Task<RpcHealthReport> GetHealthReportAsync();
    Task<RpcEndpointHealth> PingEndpointAsync(int chainId);
}
