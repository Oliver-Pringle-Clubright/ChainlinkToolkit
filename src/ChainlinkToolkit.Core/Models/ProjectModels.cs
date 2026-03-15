namespace ChainlinkToolkit.Core.Models;

public record ScannedProject(
    string Name,
    string Path,
    string ProjectType,
    List<string> ChainlinkServicesUsed,
    DateTime LastModified);

public record ProjectDetail(
    string Name,
    string Path,
    string ProjectType,
    List<string> ChainlinkServicesUsed,
    List<string> Dependencies,
    List<string> SolutionFiles,
    DateTime LastModified);

public record ScannedProjectWithId(
    int Id,
    string Name,
    string Path,
    string ProjectType,
    List<string> ChainlinkServicesUsed,
    DateTime LastModified,
    int? WalletId = null);

public record BuildResult(
    string ProjectPath,
    bool Success,
    string Output,
    string? Errors);
