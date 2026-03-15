namespace ChainlinkToolkit.Core.Models;

public record RpcHealthReport(
    List<RpcEndpointHealth> Endpoints,
    DateTime GeneratedAt);

public record RpcEndpointHealth(
    string RpcUrl,
    int ChainId,
    string NetworkName,
    bool IsReachable,
    double LatencyMs,
    long LatestBlock,
    string CircuitBreakerState,  // "Closed", "Open", "HalfOpen"
    int ConsecutiveFailures,
    string? LastErrorMessage);
