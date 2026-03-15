using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Tracks the lifecycle of CCIP cross-chain messages from sending through commitment
/// to execution, computing latency and aggregating summary statistics.
/// </summary>
public class CcipLifecycleService : ICcipLifecycleService
{
    private readonly CcipMessageRepository _ccipRepo;
    private readonly ICcipService _ccipService;
    private readonly EthereumClientManager _clientManager;
    private readonly ToolkitSettings _settings;
    private readonly ILogger<CcipLifecycleService> _logger;

    public CcipLifecycleService(
        CcipMessageRepository ccipRepo,
        ICcipService ccipService,
        EthereumClientManager clientManager,
        IOptions<ToolkitSettings> settings,
        ILogger<CcipLifecycleService> logger)
    {
        _ccipRepo = ccipRepo;
        _ccipService = ccipService;
        _clientManager = clientManager;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<CcipMessageLifecycle> TrackMessageAsync(
        string messageId, int sourceChainId, int destChainId)
    {
        _logger.LogInformation(
            "Tracking CCIP message {MessageId} from chain {Source} to chain {Dest}",
            messageId, sourceChainId, destChainId);

        // 1. Try to find the message in the repository
        var stored = await _ccipRepo.GetByMessageIdAsync(messageId);

        string status;
        string? sourceTxHash = null;
        DateTime sentAt;
        DateTime? completedAt = null;

        if (stored != null)
        {
            status = stored.Status;
            sourceTxHash = stored.TransactionHash;
            sentAt = stored.SentAt;
            completedAt = stored.CompletedAt;

            // 2. If the message is not yet finalized, check the current status via ICcipService
            if (status is "Sent" or "Committed")
            {
                try
                {
                    var liveStatus = await _ccipService.GetMessageStatusAsync(
                        messageId, sourceChainId, destChainId);

                    if (liveStatus.Status != status)
                    {
                        _logger.LogInformation(
                            "CCIP message {MessageId} status changed: {Old} -> {New}",
                            messageId, status, liveStatus.Status);

                        status = liveStatus.Status;
                        completedAt = status is "Executed" or "Failed"
                            ? DateTime.UtcNow
                            : null;

                        // Persist the updated status
                        await _ccipRepo.UpdateStatusAsync(messageId, status, completedAt);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(
                        ex,
                        "Could not query live status for CCIP message {MessageId}; using stored status",
                        messageId);
                }
            }
        }
        else
        {
            // Message not in the database — query ICcipService directly
            try
            {
                var liveStatus = await _ccipService.GetMessageStatusAsync(
                    messageId, sourceChainId, destChainId);

                status = liveStatus.Status;
                sourceTxHash = liveStatus.TransactionHash;
                sentAt = liveStatus.SentAt;
                completedAt = liveStatus.CompletedAt;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "CCIP message {MessageId} not found in database and live query failed",
                    messageId);

                status = "Unknown";
                sentAt = DateTime.UtcNow;
            }
        }

        // 3. Compute latency if executed
        double? latencySeconds = null;
        if (completedAt.HasValue)
        {
            latencySeconds = (completedAt.Value - sentAt).TotalSeconds;
        }

        // 4. Resolve network names
        var sourceNetwork = ResolveNetworkName(sourceChainId);
        var destNetwork = ResolveNetworkName(destChainId);

        return new CcipMessageLifecycle(
            MessageId: messageId,
            SourceChainId: sourceChainId,
            DestChainId: destChainId,
            Status: status,
            SourceTxHash: sourceTxHash,
            DestTxHash: null, // destination tx not tracked in current schema
            SentAt: sentAt,
            CommittedAt: status is "Committed" or "Executed" ? completedAt : null,
            ExecutedAt: status == "Executed" ? completedAt : null,
            LatencySeconds: latencySeconds,
            SourceNetwork: sourceNetwork,
            DestNetwork: destNetwork);
    }

    public async Task<CcipPendingSummary> GetPendingSummaryAsync(int limit = 50)
    {
        _logger.LogInformation("Building CCIP pending summary (limit={Limit})", limit);

        var recentMessages = await GetRecentMessagesAsync(limit);

        int pending = 0, committed = 0, executed = 0, failed = 0;
        var latencies = new List<double>();

        foreach (var msg in recentMessages)
        {
            switch (msg.Status)
            {
                case "Sent":
                    pending++;
                    break;
                case "Committed":
                    committed++;
                    break;
                case "Executed":
                    executed++;
                    if (msg.LatencySeconds.HasValue)
                        latencies.Add(msg.LatencySeconds.Value);
                    break;
                case "Failed":
                    failed++;
                    break;
                default:
                    pending++; // treat unknown as pending
                    break;
            }
        }

        double avgLatency = latencies.Count > 0
            ? latencies.Average()
            : 0.0;

        return new CcipPendingSummary(
            TotalTracked: recentMessages.Count,
            Pending: pending,
            Committed: committed,
            Executed: executed,
            Failed: failed,
            AvgLatencySeconds: Math.Round(avgLatency, 2),
            RecentMessages: recentMessages);
    }

    public async Task<List<CcipMessageLifecycle>> GetRecentMessagesAsync(int limit = 50)
    {
        _logger.LogDebug("Fetching recent CCIP messages (limit={Limit})", limit);

        var stored = await _ccipRepo.GetRecentAsync(limit);

        var results = new List<CcipMessageLifecycle>(stored.Count);

        foreach (var msg in stored)
        {
            // CcipMessageStatus stores SourceChain/DestChain as string representations of chain IDs
            int.TryParse(msg.SourceChain, out var sourceChainId);
            int.TryParse(msg.DestChain, out var destChainId);

            double? latencySeconds = null;
            if (msg.CompletedAt.HasValue)
            {
                latencySeconds = (msg.CompletedAt.Value - msg.SentAt).TotalSeconds;
            }

            var sourceNetwork = ResolveNetworkName(sourceChainId);
            var destNetwork = ResolveNetworkName(destChainId);

            results.Add(new CcipMessageLifecycle(
                MessageId: msg.MessageId,
                SourceChainId: sourceChainId,
                DestChainId: destChainId,
                Status: msg.Status,
                SourceTxHash: msg.TransactionHash,
                DestTxHash: null,
                SentAt: msg.SentAt,
                CommittedAt: msg.Status is "Committed" or "Executed" ? msg.CompletedAt : null,
                ExecutedAt: msg.Status == "Executed" ? msg.CompletedAt : null,
                LatencySeconds: latencySeconds,
                SourceNetwork: sourceNetwork,
                DestNetwork: destNetwork));
        }

        return results;
    }

    private string ResolveNetworkName(int chainId)
    {
        if (chainId == 0)
            return "Unknown";

        var config = _clientManager.GetNetworkConfig(chainId);
        return config?.Name ?? $"Chain {chainId}";
    }
}
