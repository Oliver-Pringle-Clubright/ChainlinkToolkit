namespace ChainlinkToolkit.Core.Interfaces;

/// <summary>
/// Incrementally syncs on-chain events (subscription creation, funding, consumer changes)
/// using block cursors to avoid full re-scans.
/// </summary>
public interface IEventSyncService
{
    /// <summary>
    /// Runs one incremental sync pass for all enabled chains.
    /// </summary>
    Task SyncAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Syncs events for a single chain.
    /// </summary>
    Task SyncChainAsync(int chainId, CancellationToken ct = default);

    /// <summary>
    /// Fired when sync progress is updated.
    /// </summary>
    event Action<EventSyncProgress>? OnProgress;
}

public record EventSyncProgress(
    int ChainId,
    string NetworkName,
    string Stage,
    long FromBlock,
    long ToBlock,
    int NewEventsFound);
