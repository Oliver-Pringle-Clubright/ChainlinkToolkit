using System.Diagnostics;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using ChainlinkToolkit.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChainlinkToolkit.Blockchain.ProjectScanner;

/// <summary>
/// Scans the filesystem for projects that use Chainlink services, detects usage patterns,
/// and can trigger builds for .NET projects.
/// </summary>
public class ProjectScannerService : IProjectScannerService
{
    private readonly ToolkitSettings _settings;
    private readonly SqlConnectionFactory _dbFactory;
    private readonly ILogger<ProjectScannerService> _logger;

    private static readonly string[] ChainlinkKeywords =
    {
        "Chainlink", "VRF", "CCIP", "Automation", "Functions",
        "Price Feed", "Data Streams", "Nethereum", "chainlink",
        "AggregatorV3Interface", "VRFConsumerBase", "AutomationCompatible",
        "CCIPReceiver", "FunctionsClient"
    };

    private static readonly string[] ProjectFilePatterns =
    {
        "*.sln", "*.csproj", "package.json"
    };

    public ProjectScannerService(
        IOptions<ToolkitSettings> settings,
        SqlConnectionFactory dbFactory,
        ILogger<ProjectScannerService> logger)
    {
        _settings = settings.Value;
        _dbFactory = dbFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ScannedProject>> ScanProjectsAsync(string rootPath)
    {
        if (!Directory.Exists(rootPath))
        {
            _logger.LogWarning("Scan root path does not exist: {Path}", rootPath);
            return Array.Empty<ScannedProject>();
        }

        _logger.LogInformation("Scanning for projects in {RootPath}", rootPath);

        var projects = new List<ScannedProject>();
        var scannedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var pattern in ProjectFilePatterns)
        {
            var files = Directory.EnumerateFiles(rootPath, pattern, new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                MaxRecursionDepth = 6
            });

            foreach (var file in files)
            {
                // Skip node_modules, bin, obj, and other build artifact directories
                if (ShouldSkipPath(file))
                    continue;

                var projectDir = Path.GetDirectoryName(file)!;

                // Avoid scanning the same directory multiple times
                if (!scannedDirs.Add(projectDir))
                    continue;

                try
                {
                    var chainlinkServices = await DetectChainlinkServicesAsync(projectDir);

                    var projectName = DetermineProjectName(file);
                    var projectType = DetermineProjectType(file);
                    var lastModified = File.GetLastWriteTimeUtc(file);

                    var project = new ScannedProject(
                        projectName,
                        projectDir,
                        projectType,
                        chainlinkServices,
                        lastModified);

                    projects.Add(project);

                    if (chainlinkServices.Count > 0)
                    {
                        _logger.LogInformation(
                            "Found Chainlink project: {Name} ({Type}) using: {Services}",
                            projectName, projectType, string.Join(", ", chainlinkServices));
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to scan project at {File}", file);
                }
            }
        }

        // Store results in DB
        await StoreScannedProjectsAsync(projects);

        _logger.LogInformation("Scan complete: found {Total} projects, {Chainlink} using Chainlink",
            projects.Count, projects.Count(p => p.ChainlinkServicesUsed.Count > 0));

        return projects.AsReadOnly();
    }

    public async Task<ProjectDetail?> GetProjectDetailAsync(string projectPath)
    {
        if (!Directory.Exists(projectPath))
            return null;

        var chainlinkServices = await DetectChainlinkServicesAsync(projectPath);
        var dependencies = DetectDependencies(projectPath);
        var solutionFiles = Directory.EnumerateFiles(projectPath, "*.sln", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(f => f != null)
            .Cast<string>()
            .ToList();

        // Also check parent directory for solution files
        var parentDir = Directory.GetParent(projectPath)?.FullName;
        if (parentDir != null)
        {
            solutionFiles.AddRange(
                Directory.EnumerateFiles(parentDir, "*.sln", SearchOption.TopDirectoryOnly)
                    .Select(Path.GetFileName)
                    .Where(f => f != null)
                    .Cast<string>());
        }

        var projectType = DetectProjectTypeFromDirectory(projectPath);
        var projectName = Path.GetFileName(projectPath);
        var lastModified = Directory.GetLastWriteTimeUtc(projectPath);

        return new ProjectDetail(
            projectName,
            projectPath,
            projectType,
            chainlinkServices,
            dependencies,
            solutionFiles,
            lastModified);
    }

    public async Task<IReadOnlyList<ScannedProject>> ListChainlinkProjectsAsync()
    {
        // Check DB first for previously scanned projects
        var dbProjects = await GetStoredProjectsAsync();

        if (dbProjects.Count > 0)
            return dbProjects;

        // If no stored results, perform a fresh scan
        return await ScanProjectsAsync(_settings.ProjectScanRoot);
    }

    public async Task<BuildResult> BuildProjectAsync(string projectPath)
    {
        // Find a .sln or .csproj to build
        var buildTarget = FindBuildTarget(projectPath);
        if (buildTarget == null)
        {
            return new BuildResult(
                projectPath,
                Success: false,
                Output: string.Empty,
                Errors: "No .sln or .csproj file found in the specified path.");
        }

        _logger.LogInformation("Building project: {Target}", buildTarget);

        try
        {
            var processInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"build \"{buildTarget}\" --no-restore",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = projectPath
            };

            using var process = Process.Start(processInfo);
            if (process == null)
            {
                return new BuildResult(projectPath, false, string.Empty, "Failed to start build process.");
            }

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();

            await process.WaitForExitAsync();

            var output = await outputTask;
            var errors = await errorTask;

            var success = process.ExitCode == 0;

            _logger.LogInformation("Build {Status} for {Target}: exit code {Code}",
                success ? "succeeded" : "failed", buildTarget, process.ExitCode);

            return new BuildResult(
                projectPath,
                success,
                output,
                string.IsNullOrWhiteSpace(errors) ? null : errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Build failed for {Path}", projectPath);
            return new BuildResult(projectPath, false, string.Empty, ex.Message);
        }
    }

    private async Task<List<string>> DetectChainlinkServicesAsync(string directoryPath)
    {
        var detectedServices = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Scan source code files for Chainlink keywords
        var sourceExtensions = new[] { "*.cs", "*.js", "*.ts", "*.sol", "*.json", "*.yaml", "*.yml" };

        foreach (var ext in sourceExtensions)
        {
            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(directoryPath, ext, new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = true,
                    MaxRecursionDepth = 4
                });
            }
            catch
            {
                continue;
            }

            foreach (var file in files)
            {
                if (ShouldSkipPath(file))
                    continue;

                try
                {
                    // Read file content (limit size to avoid reading huge files)
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.Length > 1_000_000) // Skip files > 1MB
                        continue;

                    var content = await File.ReadAllTextAsync(file);

                    foreach (var keyword in ChainlinkKeywords)
                    {
                        if (content.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                        {
                            var service = MapKeywordToService(keyword);
                            if (service != null)
                                detectedServices.Add(service);
                        }
                    }
                }
                catch
                {
                    // Skip files that can't be read
                }
            }
        }

        return detectedServices.ToList();
    }

    private static string? MapKeywordToService(string keyword)
    {
        return keyword.ToUpperInvariant() switch
        {
            "VRF" or "VRFCONSUMERBASE" => "VRF",
            "CCIP" or "CCIPRECEIVER" => "CCIP",
            "AUTOMATION" or "AUTOMATIONCOMPATIBLE" => "Automation",
            "FUNCTIONS" or "FUNCTIONSCLIENT" => "Functions",
            "PRICE FEED" or "AGGREGATORV3INTERFACE" => "Price Feed",
            "DATA STREAMS" => "Data Streams",
            "CHAINLINK" => "Chainlink (General)",
            "NETHEREUM" => "Nethereum",
            _ => null
        };
    }

    private static bool ShouldSkipPath(string path)
    {
        var skipDirs = new[] { "node_modules", "bin", "obj", ".git", ".vs", "packages",
            "TestResults", "dist", "build", ".nuget" };
        return skipDirs.Any(d => path.Contains(Path.DirectorySeparatorChar + d + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/" + d + "/", StringComparison.OrdinalIgnoreCase));
    }

    private static string DetermineProjectName(string projectFile)
    {
        var fileName = Path.GetFileNameWithoutExtension(projectFile);
        if (fileName == "package")
        {
            // For package.json, use the parent directory name
            return Path.GetFileName(Path.GetDirectoryName(projectFile)!) ?? fileName;
        }
        return fileName;
    }

    private static string DetermineProjectType(string projectFile)
    {
        var ext = Path.GetExtension(projectFile).ToLowerInvariant();
        return ext switch
        {
            ".sln" => "dotnet-solution",
            ".csproj" => "dotnet-project",
            ".json" when Path.GetFileName(projectFile) == "package.json" => "node-project",
            _ => "unknown"
        };
    }

    private static string DetectProjectTypeFromDirectory(string directoryPath)
    {
        if (Directory.EnumerateFiles(directoryPath, "*.sln", SearchOption.TopDirectoryOnly).Any())
            return "dotnet-solution";
        if (Directory.EnumerateFiles(directoryPath, "*.csproj", SearchOption.TopDirectoryOnly).Any())
            return "dotnet-project";
        if (File.Exists(Path.Combine(directoryPath, "package.json")))
            return "node-project";
        return "unknown";
    }

    private static List<string> DetectDependencies(string directoryPath)
    {
        var deps = new List<string>();

        // Check .csproj files for PackageReference
        foreach (var csproj in Directory.EnumerateFiles(directoryPath, "*.csproj",
            new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 2 }))
        {
            try
            {
                var content = File.ReadAllText(csproj);
                // Simple regex-free parsing: look for PackageReference Include="..."
                var idx = 0;
                while ((idx = content.IndexOf("PackageReference Include=\"", idx, StringComparison.Ordinal)) >= 0)
                {
                    idx += "PackageReference Include=\"".Length;
                    var end = content.IndexOf('"', idx);
                    if (end > idx)
                    {
                        deps.Add(content[idx..end]);
                        idx = end;
                    }
                    else break;
                }
            }
            catch { /* skip unreadable files */ }
        }

        // Check package.json for dependencies
        var packageJson = Path.Combine(directoryPath, "package.json");
        if (File.Exists(packageJson))
        {
            try
            {
                var content = File.ReadAllText(packageJson);
                // Simple extraction: look for dependency keys (not full JSON parsing)
                if (content.Contains("@chainlink", StringComparison.OrdinalIgnoreCase))
                    deps.Add("@chainlink/*");
                if (content.Contains("ethers", StringComparison.OrdinalIgnoreCase))
                    deps.Add("ethers");
                if (content.Contains("hardhat", StringComparison.OrdinalIgnoreCase))
                    deps.Add("hardhat");
                if (content.Contains("web3", StringComparison.OrdinalIgnoreCase))
                    deps.Add("web3");
            }
            catch { /* skip */ }
        }

        return deps.Distinct().ToList();
    }

    private static string? FindBuildTarget(string directoryPath)
    {
        // Prefer .sln files over .csproj
        var sln = Directory.EnumerateFiles(directoryPath, "*.sln", SearchOption.TopDirectoryOnly).FirstOrDefault();
        if (sln != null) return sln;

        var csproj = Directory.EnumerateFiles(directoryPath, "*.csproj", SearchOption.TopDirectoryOnly).FirstOrDefault();
        if (csproj != null) return csproj;

        // Check one level deeper
        sln = Directory.EnumerateFiles(directoryPath, "*.sln",
            new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 1, IgnoreInaccessible = true })
            .FirstOrDefault();
        if (sln != null) return sln;

        csproj = Directory.EnumerateFiles(directoryPath, "*.csproj",
            new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 1, IgnoreInaccessible = true })
            .FirstOrDefault();

        return csproj;
    }

    private async Task StoreScannedProjectsAsync(List<ScannedProject> projects)
    {
        try
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();

            foreach (var project in projects.Where(p => p.ChainlinkServicesUsed.Count > 0))
            {
                using var cmd = new SqlCommand(@"
                    MERGE INTO Projects AS target
                    USING (SELECT @Path AS Path) AS source
                    ON target.Path = source.Path
                    WHEN MATCHED THEN
                        UPDATE SET Name = @Name, ProjectType = @Type,
                                   ChainlinkServices = @Services, LastScanned = SYSUTCDATETIME()
                    WHEN NOT MATCHED THEN
                        INSERT (Name, Path, ProjectType, ChainlinkServices, LastScanned)
                        VALUES (@Name, @Path, @Type, @Services, SYSUTCDATETIME());", conn);
                cmd.Parameters.AddWithValue("@Name", project.Name);
                cmd.Parameters.AddWithValue("@Path", project.Path);
                cmd.Parameters.AddWithValue("@Type", project.ProjectType);
                cmd.Parameters.AddWithValue("@Services", string.Join(",", project.ChainlinkServicesUsed));

                await cmd.ExecuteNonQueryAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to store scanned projects");
        }
    }

    private async Task<List<ScannedProject>> GetStoredProjectsAsync()
    {
        var projects = new List<ScannedProject>();

        try
        {
            using var conn = _dbFactory.CreateConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(
                "SELECT Name, Path, ProjectType, ChainlinkServices, LastScanned FROM Projects ORDER BY LastScanned DESC",
                conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var services = reader.IsDBNull(3)
                    ? new List<string>()
                    : reader.GetString(3).Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();

                projects.Add(new ScannedProject(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    services,
                    reader.GetDateTime(4)));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load stored projects from database");
        }

        return projects;
    }
}
