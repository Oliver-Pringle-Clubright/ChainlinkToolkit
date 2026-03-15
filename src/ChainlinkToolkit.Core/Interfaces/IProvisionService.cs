using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

/// <summary>
/// Reads a project's chainlink.json manifest and provisions all required
/// subscriptions, consumers, and funding across all specified chains.
/// </summary>
public interface IProvisionService
{
    /// <summary>
    /// Loads a chainlink.json manifest from the given project directory.
    /// </summary>
    Task<ProjectManifest?> LoadManifestAsync(string projectPath);

    /// <summary>
    /// Saves a chainlink.json manifest to the given project directory.
    /// </summary>
    Task SaveManifestAsync(string projectPath, ProjectManifest manifest);

    /// <summary>
    /// Provisions all subscriptions, consumers, and funding declared in the manifest.
    /// Idempotent — skips resources that already exist.
    /// </summary>
    Task<ProvisionResult> ProvisionAsync(ProjectManifest manifest, CancellationToken ct = default);

    /// <summary>
    /// Checks the health of all subscriptions for a project: balance levels,
    /// consumer registration, and chain connectivity.
    /// </summary>
    Task<ProjectHealthReport> CheckHealthAsync(ProjectManifest manifest, CancellationToken ct = default);

    /// <summary>
    /// Tops up all subscriptions that are below their minimum funding level.
    /// </summary>
    Task<ProvisionResult> TopUpAsync(ProjectManifest manifest, CancellationToken ct = default);

    /// <summary>
    /// Generates a manifest by scanning a project directory for Solidity contracts,
    /// deployed addresses, and Chainlink service usage.
    /// </summary>
    Task<ProjectManifest> GenerateManifestAsync(string projectPath, CancellationToken ct = default);
}
