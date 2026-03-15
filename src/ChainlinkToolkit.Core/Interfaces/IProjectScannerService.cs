using ChainlinkToolkit.Core.Models;

namespace ChainlinkToolkit.Core.Interfaces;

public interface IProjectScannerService
{
    Task<IReadOnlyList<ScannedProject>> ScanProjectsAsync(string rootPath);
    Task<ProjectDetail?> GetProjectDetailAsync(string projectPath);
    Task<IReadOnlyList<ScannedProject>> ListChainlinkProjectsAsync();
    Task<BuildResult> BuildProjectAsync(string projectPath);
}
