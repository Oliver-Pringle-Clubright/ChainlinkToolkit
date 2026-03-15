using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core.Interfaces;
using ChainlinkToolkit.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class ProvisionTools
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    [McpServerTool, Description("Generate a chainlink.json manifest for a project by scanning its Solidity contracts for VRF/Functions usage and Foundry broadcast/ for deployed addresses")]
    public static async Task<string> generate_manifest(
        IServiceProvider serviceProvider,
        [Description("Full path to the project directory to scan")] string projectPath,
        [Description("If true, also saves the generated manifest as chainlink.json in the project directory")] bool save = false)
    {
        var service = serviceProvider.GetRequiredService<IProvisionService>();
        var manifest = await service.GenerateManifestAsync(projectPath);

        if (save)
            await service.SaveManifestAsync(projectPath, manifest);

        return JsonSerializer.Serialize(manifest, JsonOpts);
    }

    [McpServerTool, Description("Load an existing chainlink.json manifest from a project directory")]
    public static async Task<string> load_manifest(
        IServiceProvider serviceProvider,
        [Description("Full path to the project directory containing chainlink.json")] string projectPath)
    {
        var service = serviceProvider.GetRequiredService<IProvisionService>();
        var manifest = await service.LoadManifestAsync(projectPath);

        if (manifest is null)
            return JsonSerializer.Serialize(new { error = "No chainlink.json found", projectPath });

        return JsonSerializer.Serialize(manifest, JsonOpts);
    }

    [McpServerTool, Description("Save a chainlink.json manifest to a project directory. Accepts a full manifest JSON object.")]
    public static async Task<string> save_manifest(
        IServiceProvider serviceProvider,
        [Description("Full path to the project directory")] string projectPath,
        [Description("The manifest JSON to save")] string manifestJson)
    {
        var service = serviceProvider.GetRequiredService<IProvisionService>();
        var manifest = JsonSerializer.Deserialize<ProjectManifest>(manifestJson)
            ?? throw new ArgumentException("Invalid manifest JSON");

        await service.SaveManifestAsync(projectPath, manifest);
        return JsonSerializer.Serialize(new { success = true, path = Path.Combine(projectPath, "chainlink.json") });
    }

    [McpServerTool, Description("Provision all Chainlink subscriptions, consumers, and funding for a project. Reads the chainlink.json manifest and creates anything missing. Idempotent — safe to run repeatedly.")]
    public static async Task<string> provision_project(
        IServiceProvider serviceProvider,
        [Description("Full path to the project directory containing chainlink.json")] string projectPath)
    {
        var service = serviceProvider.GetRequiredService<IProvisionService>();
        var manifest = await service.LoadManifestAsync(projectPath)
            ?? throw new InvalidOperationException($"No chainlink.json found in {projectPath}. Run generate_manifest first.");

        var result = await service.ProvisionAsync(manifest);

        // Save updated manifest (may now contain created subscription IDs)
        await service.SaveManifestAsync(projectPath, manifest);

        return JsonSerializer.Serialize(result, JsonOpts);
    }

    [McpServerTool, Description("Check health of all Chainlink subscriptions for a project: balance levels, consumer registration, and chain connectivity")]
    public static async Task<string> check_project_health(
        IServiceProvider serviceProvider,
        [Description("Full path to the project directory containing chainlink.json")] string projectPath)
    {
        var service = serviceProvider.GetRequiredService<IProvisionService>();
        var manifest = await service.LoadManifestAsync(projectPath)
            ?? throw new InvalidOperationException($"No chainlink.json found in {projectPath}. Run generate_manifest first.");

        var report = await service.CheckHealthAsync(manifest);
        return JsonSerializer.Serialize(report, JsonOpts);
    }

    [McpServerTool, Description("Top up all underfunded Chainlink subscriptions for a project. Funds the difference between current balance and the minimum required amount in chainlink.json.")]
    public static async Task<string> top_up_project(
        IServiceProvider serviceProvider,
        [Description("Full path to the project directory containing chainlink.json")] string projectPath)
    {
        var service = serviceProvider.GetRequiredService<IProvisionService>();
        var manifest = await service.LoadManifestAsync(projectPath)
            ?? throw new InvalidOperationException($"No chainlink.json found in {projectPath}. Run generate_manifest first.");

        var result = await service.TopUpAsync(manifest);
        return JsonSerializer.Serialize(result, JsonOpts);
    }

    [McpServerTool, Description("Generate manifest, provision everything, and check health — full one-shot setup for a Chainlink project")]
    public static async Task<string> setup_project(
        IServiceProvider serviceProvider,
        [Description("Full path to the project directory")] string projectPath)
    {
        var service = serviceProvider.GetRequiredService<IProvisionService>();

        // Step 1: Load existing or generate new manifest
        var manifest = await service.LoadManifestAsync(projectPath);
        if (manifest is null)
        {
            manifest = await service.GenerateManifestAsync(projectPath);
            await service.SaveManifestAsync(projectPath, manifest);
        }

        // Step 2: Provision everything
        var provisionResult = await service.ProvisionAsync(manifest);
        await service.SaveManifestAsync(projectPath, manifest);

        // Step 3: Check health
        var healthReport = await service.CheckHealthAsync(manifest);

        return JsonSerializer.Serialize(new
        {
            manifest,
            provision = provisionResult,
            health = healthReport
        }, JsonOpts);
    }
}
