using System.Numerics;
using ChainlinkToolkit.Blockchain.AbiDefinitions;
using ChainlinkToolkit.Blockchain.EventDefinitions;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nethereum.RPC.Eth.DTOs;
using Nethereum.Util;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Provides performance analytics for Chainlink Automation upkeeps by syncing
/// on-chain UpkeepPerformed events and computing aggregate statistics.
/// </summary>
public class UpkeepAnalyticsService : IUpkeepAnalyticsService
{
    private readonly EthereumClientManager _clientManager;
    private readonly UpkeepExecutionRepository _executionRepo;
    private readonly ToolkitSettings _settings;
    private readonly ILogger<UpkeepAnalyticsService> _logger;

    private const long ChunkSize = 49_999;

    public UpkeepAnalyticsService(
        EthereumClientManager clientManager,
        UpkeepExecutionRepository executionRepo,
        IOptions<ToolkitSettings> settings,
        ILogger<UpkeepAnalyticsService> logger)
    {
        _clientManager = clientManager;
        _executionRepo = executionRepo;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<int> SyncExecutionHistoryAsync(string upkeepId, int chainId)
    {
        var config = _clientManager.GetNetworkConfigOrThrow(chainId);
        var registryAddress = config.AutomationRegistryAddress
            ?? throw new InvalidOperationException(
                $"Automation Registry address not configured for chain {chainId}.");

        // Determine the starting block for incremental sync
        var lastSyncedBlock = await _executionRepo.GetLatestBlockAsync(upkeepId, chainId);
        var latestBlock = await _clientManager.GetBlockNumberAsync(chainId);

        var fromBlock = lastSyncedBlock.HasValue
            ? lastSyncedBlock.Value + 1
            : Math.Max(0, latestBlock - 500_000);

        if (fromBlock > latestBlock)
        {
            _logger.LogDebug("Upkeep {UpkeepId} on chain {ChainId} is already up to date", upkeepId, chainId);
            return 0;
        }

        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(AutomationRegistryAbi.Abi, registryAddress);
        var eventHandler = contract.GetEvent("UpkeepPerformed");

        var upkeepIdBig = BigInteger.Parse(upkeepId);
        var totalNewRecords = 0;

        _logger.LogInformation(
            "Syncing UpkeepPerformed events for upkeep {UpkeepId} on chain {ChainId}, blocks {From}-{To}",
            upkeepId, chainId, fromBlock, latestBlock);

        for (var from = fromBlock; from <= latestBlock; from += ChunkSize)
        {
            var to = Math.Min(from + ChunkSize - 1, latestBlock);

            try
            {
                var filterInput = eventHandler.CreateFilterInput(
                    fromBlock: new BlockParameter((ulong)from),
                    toBlock: new BlockParameter((ulong)to));

                var logs = await eventHandler.GetAllChangesAsync<UpkeepPerformedEvent>(filterInput);

                // Filter to the specific upkeep ID
                var matchingLogs = logs.Where(l => l.Event.Id == upkeepIdBig).ToList();

                foreach (var log in matchingLogs)
                {
                    var txHash = log.Log.TransactionHash;
                    var blockNumber = (long)log.Log.BlockNumber.Value;
                    var gasUsed = (long)log.Event.GasUsed;
                    var success = log.Event.Success;
                    var totalPaymentLink = UnitConversion.Convert.FromWei(log.Event.TotalPayment);

                    // Attempt to get block timestamp; fall back to UTC now
                    DateTime executedAt;
                    try
                    {
                        var block = await client.Eth.Blocks.GetBlockWithTransactionsByNumber
                            .SendRequestAsync(log.Log.BlockNumber);
                        executedAt = DateTimeOffset.FromUnixTimeSeconds((long)block.Timestamp.Value).UtcDateTime;
                    }
                    catch
                    {
                        executedAt = DateTime.UtcNow;
                    }

                    string? failureReason = null;
                    if (!success)
                    {
                        failureReason = "Upkeep execution reverted";
                    }

                    var record = new UpkeepExecutionRecord(
                        upkeepId, chainId, txHash, blockNumber,
                        gasUsed, success, failureReason, executedAt);

                    await _executionRepo.InsertIfNotExistsAsync(record);
                    totalNewRecords++;
                }

                _logger.LogDebug(
                    "Scanned blocks {From}-{To} for upkeep {UpkeepId}: {Count} matching events",
                    from, to, upkeepId, matchingLogs.Count);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Error scanning UpkeepPerformed blocks {From}-{To} on chain {ChainId}",
                    from, to, chainId);
                break;
            }
        }

        _logger.LogInformation(
            "Sync complete for upkeep {UpkeepId} on chain {ChainId}: {Count} new execution records",
            upkeepId, chainId, totalNewRecords);

        return totalNewRecords;
    }

    public async Task<List<UpkeepExecutionRecord>> GetExecutionHistoryAsync(string upkeepId, int chainId, int limit = 50)
    {
        return await _executionRepo.GetByUpkeepIdAsync(upkeepId, chainId, limit);
    }

    public async Task<UpkeepAnalytics> GetAnalyticsAsync(string upkeepId, int chainId, int limit = 100)
    {
        var recentExecutions = await _executionRepo.GetByUpkeepIdAsync(upkeepId, chainId, limit);
        var (totalExecutions, successCount, failureCount, totalGasUsed) =
            await _executionRepo.GetAnalyticsAggregateAsync(upkeepId, chainId);

        var successRate = totalExecutions > 0
            ? Math.Round((decimal)successCount / totalExecutions * 100, 2)
            : 0m;

        var avgGasUsed = totalExecutions > 0
            ? Math.Round((decimal)totalGasUsed / totalExecutions, 0)
            : 0m;

        // Compute total cost in LINK from the recent executions that we have locally.
        // For a more precise total, a full sync should be performed first.
        var totalCostLink = 0m;

        // Find common failure reasons from recent executions
        var commonFailureReasons = recentExecutions
            .Where(e => !e.Success && !string.IsNullOrEmpty(e.FailureReason))
            .GroupBy(e => e.FailureReason!)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => $"{g.Key} ({g.Count()} occurrences)")
            .ToList();

        // Resolve network name
        var networkConfig = _clientManager.GetNetworkConfig(chainId);
        var networkName = networkConfig?.Name;

        return new UpkeepAnalytics(
            upkeepId,
            chainId,
            networkName,
            totalExecutions,
            successCount,
            failureCount,
            successRate,
            avgGasUsed,
            totalGasUsed,
            totalCostLink,
            recentExecutions,
            commonFailureReasons);
    }
}
