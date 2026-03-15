using System.Diagnostics;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Provides health-check and latency information for all configured RPC endpoints,
/// including circuit breaker state from the retry policy.
/// </summary>
public class RpcHealthService : IRpcHealthService
{
    private readonly EthereumClientManager _clientManager;
    private readonly RpcRetryPolicy _retryPolicy;
    private readonly ToolkitSettings _settings;
    private readonly ILogger<RpcHealthService> _logger;

    public RpcHealthService(
        EthereumClientManager clientManager,
        RpcRetryPolicy retryPolicy,
        IOptions<ToolkitSettings> settings,
        ILogger<RpcHealthService> logger)
    {
        _clientManager = clientManager;
        _retryPolicy = retryPolicy;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<RpcHealthReport> GetHealthReportAsync()
    {
        _logger.LogInformation("Generating RPC health report for {Count} configured networks",
            _settings.Networks.Count);

        var tasks = _settings.Networks.Values
            .Select(n => PingEndpointAsync(n.ChainId))
            .ToList();

        var results = await Task.WhenAll(tasks);

        return new RpcHealthReport(
            Endpoints: results.ToList(),
            GeneratedAt: DateTime.UtcNow);
    }

    public async Task<RpcEndpointHealth> PingEndpointAsync(int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var rpcUrl = config.RpcUrl;
        var sw = Stopwatch.StartNew();

        try
        {
            var client = _clientManager.GetClient(chainId);
            var blockNumber = await client.Eth.Blocks.GetBlockNumber.SendRequestAsync();
            sw.Stop();

            var (circuitState, consecutiveFailures) = _retryPolicy.GetCircuitInfo(rpcUrl);

            _logger.LogDebug(
                "RPC ping OK: {Network} ({ChainId}) — block {Block}, latency {Latency:F1}ms, circuit {State}",
                config.Name, chainId, (long)blockNumber.Value, sw.Elapsed.TotalMilliseconds, circuitState);

            return new RpcEndpointHealth(
                RpcUrl: rpcUrl,
                ChainId: chainId,
                NetworkName: config.Name,
                IsReachable: true,
                LatencyMs: Math.Round(sw.Elapsed.TotalMilliseconds, 1),
                LatestBlock: (long)blockNumber.Value,
                CircuitBreakerState: circuitState,
                ConsecutiveFailures: consecutiveFailures,
                LastErrorMessage: null);
        }
        catch (Exception ex)
        {
            sw.Stop();

            var (circuitState, consecutiveFailures) = _retryPolicy.GetCircuitInfo(rpcUrl);

            _logger.LogWarning(ex,
                "RPC ping FAILED: {Network} ({ChainId}) — {Error}",
                config.Name, chainId, ex.Message);

            return new RpcEndpointHealth(
                RpcUrl: rpcUrl,
                ChainId: chainId,
                NetworkName: config.Name,
                IsReachable: false,
                LatencyMs: Math.Round(sw.Elapsed.TotalMilliseconds, 1),
                LatestBlock: 0,
                CircuitBreakerState: circuitState,
                ConsecutiveFailures: consecutiveFailures,
                LastErrorMessage: ex.Message);
        }
    }
}
