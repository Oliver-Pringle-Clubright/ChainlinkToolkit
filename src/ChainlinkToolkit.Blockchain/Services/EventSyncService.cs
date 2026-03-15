using System.Numerics;
using ChainlinkToolkit.Blockchain.AbiDefinitions;
using ChainlinkToolkit.Blockchain.EventDefinitions;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nethereum.RPC.Eth.DTOs;

namespace ChainlinkToolkit.Blockchain.Services;

/// <summary>
/// Incrementally syncs on-chain events (subscription creation, funding, consumer changes)
/// using block cursors to avoid full re-scans. Each contract+event combination maintains
/// its own cursor so that only new blocks are scanned on each pass.
/// </summary>
public class EventSyncService : IEventSyncService
{
    private readonly EthereumClientManager _clientManager;
    private readonly BlockCursorRepository _cursorRepo;
    private readonly ToolkitSettings _settings;
    private readonly ILogger<EventSyncService> _logger;

    private const long ChunkSize = 49_999;

    public event Action<EventSyncProgress>? OnProgress;

    public EventSyncService(
        EthereumClientManager clientManager,
        BlockCursorRepository cursorRepo,
        IOptions<ToolkitSettings> settings,
        ILogger<EventSyncService> logger)
    {
        _clientManager = clientManager;
        _cursorRepo = cursorRepo;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SyncAllAsync(CancellationToken ct = default)
    {
        var networks = _settings.Networks.Values.ToList();
        foreach (var network in networks)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await SyncChainAsync(network.ChainId, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Event sync failed for chain {ChainId} ({Name})",
                    network.ChainId, network.Name);
            }
        }
    }

    public async Task SyncChainAsync(int chainId, CancellationToken ct = default)
    {
        var config = _clientManager.GetNetworkConfig(chainId);
        if (config is null) return;

        var networkName = config.Name;

        // Sync VRF events if coordinator is configured
        if (!string.IsNullOrEmpty(config.VrfCoordinatorAddress))
        {
            await SyncVrfEventsAsync(chainId, networkName, config.VrfCoordinatorAddress, ct);
        }

        // Sync Functions events if router is configured
        if (!string.IsNullOrEmpty(config.FunctionsRouterAddress))
        {
            await SyncFunctionsEventsAsync(chainId, networkName, config.FunctionsRouterAddress, ct);
        }
    }

    private async Task SyncVrfEventsAsync(int chainId, string networkName, string vrfAddress, CancellationToken ct)
    {
        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(VrfCoordinatorAbi.Abi, vrfAddress);

        var latestBlock = await _clientManager.GetBlockNumberAsync(chainId);

        // SubscriptionCreated
        await SyncEventAsync<VrfSubscriptionCreatedEvent>(
            chainId, networkName, vrfAddress, "VRF_SubscriptionCreated",
            contract, "SubscriptionCreated", latestBlock, ct);

        // SubscriptionFunded
        await SyncEventAsync<VrfSubscriptionFundedEvent>(
            chainId, networkName, vrfAddress, "VRF_SubscriptionFunded",
            contract, "SubscriptionFunded", latestBlock, ct);

        // SubscriptionConsumerAdded
        await SyncEventAsync<VrfConsumerAddedEvent>(
            chainId, networkName, vrfAddress, "VRF_ConsumerAdded",
            contract, "SubscriptionConsumerAdded", latestBlock, ct);

        // SubscriptionConsumerRemoved
        await SyncEventAsync<VrfConsumerRemovedEvent>(
            chainId, networkName, vrfAddress, "VRF_ConsumerRemoved",
            contract, "SubscriptionConsumerRemoved", latestBlock, ct);

        // SubscriptionCanceled
        await SyncEventAsync<VrfSubscriptionCanceledEvent>(
            chainId, networkName, vrfAddress, "VRF_SubscriptionCanceled",
            contract, "SubscriptionCanceled", latestBlock, ct);
    }

    private async Task SyncFunctionsEventsAsync(int chainId, string networkName, string routerAddress, CancellationToken ct)
    {
        var client = _clientManager.GetClient(chainId);
        var contract = client.Eth.GetContract(FunctionsRouterAbi.Abi, routerAddress);

        var latestBlock = await _clientManager.GetBlockNumberAsync(chainId);

        // SubscriptionCreated
        await SyncEventAsync<FuncSubscriptionCreatedEvent>(
            chainId, networkName, routerAddress, "Func_SubscriptionCreated",
            contract, "SubscriptionCreated", latestBlock, ct);

        // SubscriptionFunded
        await SyncEventAsync<FuncSubscriptionFundedEvent>(
            chainId, networkName, routerAddress, "Func_SubscriptionFunded",
            contract, "SubscriptionFunded", latestBlock, ct);

        // SubscriptionConsumerAdded
        await SyncEventAsync<FuncConsumerAddedEvent>(
            chainId, networkName, routerAddress, "Func_ConsumerAdded",
            contract, "SubscriptionConsumerAdded", latestBlock, ct);

        // SubscriptionConsumerRemoved
        await SyncEventAsync<FuncConsumerRemovedEvent>(
            chainId, networkName, routerAddress, "Func_ConsumerRemoved",
            contract, "SubscriptionConsumerRemoved", latestBlock, ct);

        // SubscriptionCanceled
        await SyncEventAsync<FuncSubscriptionCanceledEvent>(
            chainId, networkName, routerAddress, "Func_SubscriptionCanceled",
            contract, "SubscriptionCanceled", latestBlock, ct);
    }

    private async Task SyncEventAsync<TEvent>(
        int chainId, string networkName, string contractAddress, string cursorKey,
        Nethereum.Contracts.Contract contract, string eventName,
        long latestBlock, CancellationToken ct)
        where TEvent : class, new()
    {
        var lastScanned = await _cursorRepo.GetLastBlockAsync(chainId, contractAddress, cursorKey);

        // On first run, default to 500k blocks back (matching existing VRF discovery window)
        var fromBlock = lastScanned.HasValue
            ? lastScanned.Value + 1
            : Math.Max(0, latestBlock - 500_000);

        if (fromBlock > latestBlock)
            return; // Already up to date

        var eventHandler = contract.GetEvent(eventName);
        var totalNewEvents = 0;

        for (var from = fromBlock; from <= latestBlock; from += ChunkSize)
        {
            ct.ThrowIfCancellationRequested();

            var to = Math.Min(from + ChunkSize - 1, latestBlock);

            try
            {
                var filterInput = eventHandler.CreateFilterInput(
                    fromBlock: new BlockParameter((ulong)from),
                    toBlock: new BlockParameter((ulong)to));

                var logs = await eventHandler.GetAllChangesAsync<TEvent>(filterInput);
                totalNewEvents += logs.Count;

                // Update cursor after successful chunk scan
                await _cursorRepo.SetLastBlockAsync(chainId, contractAddress, cursorKey, to);

                _logger.LogDebug(
                    "Synced {EventName} on chain {ChainId}: blocks {From}-{To}, {Count} events",
                    cursorKey, chainId, from, to, logs.Count);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Error scanning {EventName} blocks {From}-{To} on chain {ChainId}",
                    cursorKey, from, to, chainId);
                break; // Stop this event's scan, cursor preserves progress
            }
        }

        OnProgress?.Invoke(new EventSyncProgress(
            chainId, networkName, cursorKey, fromBlock, latestBlock, totalNewEvents));

        if (totalNewEvents > 0)
        {
            _logger.LogInformation(
                "Event sync {EventName} on {Network}: {Count} new events in blocks {From}-{To}",
                cursorKey, networkName, totalNewEvents, fromBlock, latestBlock);
        }
    }
}
