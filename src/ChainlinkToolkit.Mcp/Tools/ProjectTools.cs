using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class ProjectTools
{
    [McpServerTool, Description("Scan a directory for Chainlink-related projects and smart contract repositories")]
    public static async Task<string> scan_projects(
        IServiceProvider serviceProvider,
        [Description("The root path to scan for projects (uses configured default if not provided)")] string? rootPath = null)
    {
        var service = serviceProvider.GetRequiredService<IProjectScannerService>();
        var scanPath = rootPath;
        if (string.IsNullOrWhiteSpace(scanPath))
        {
            var settings = serviceProvider.GetRequiredService<ToolkitSettings>();
            scanPath = settings.ProjectScanRoot;
        }
        var result = await service.ScanProjectsAsync(scanPath);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get detailed information about a specific project including dependencies and Chainlink services used")]
    public static async Task<string> get_project_detail(
        IServiceProvider serviceProvider,
        [Description("The full path to the project directory")] string projectPath)
    {
        var service = serviceProvider.GetRequiredService<IProjectScannerService>();
        var result = await service.GetProjectDetailAsync(projectPath);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("List all previously scanned Chainlink-related projects")]
    public static async Task<string> list_chainlink_projects(
        IServiceProvider serviceProvider)
    {
        var service = serviceProvider.GetRequiredService<IProjectScannerService>();
        var result = await service.ListChainlinkProjectsAsync();
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Build a project and return the build output and any errors")]
    public static async Task<string> build_project(
        IServiceProvider serviceProvider,
        [Description("The full path to the project to build")] string projectPath)
    {
        var service = serviceProvider.GetRequiredService<IProjectScannerService>();
        var result = await service.BuildProjectAsync(projectPath);
        return JsonSerializer.Serialize(result);
    }
}
