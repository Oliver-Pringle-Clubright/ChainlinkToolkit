namespace ChainlinkToolkit.Core;

/// <summary>
/// Tracks whether the toolkit has completed its startup initialization
/// (database init, network seeding, settings hydration).
/// Registered as a singleton in DI so MCP tools can check readiness.
/// </summary>
public class ToolkitReadiness
{
    private readonly DateTime _startedAt = DateTime.UtcNow;
    private DateTime? _readyAt;

    public bool IsReady => _readyAt.HasValue;
    public DateTime StartedAt => _startedAt;
    public DateTime? ReadyAt => _readyAt;

    public void MarkReady() => _readyAt = DateTime.UtcNow;
}
