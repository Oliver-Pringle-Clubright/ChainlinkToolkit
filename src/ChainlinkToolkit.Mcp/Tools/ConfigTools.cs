using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Core;
using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class ConfigTools
{
    [McpServerTool, Description("Get a configuration value by its key from the toolkit's persistent configuration store")]
    public static async Task<string> get_config_value(
        IServiceProvider serviceProvider,
        [Description("The configuration key to retrieve")] string key)
    {
        var repo = serviceProvider.GetRequiredService<AppConfigRepository>();
        var value = await repo.GetAsync(key);
        return JsonSerializer.Serialize(new { key, value });
    }

    [McpServerTool, Description("Set a configuration value in the toolkit's persistent configuration store")]
    public static async Task<string> set_config_value(
        IServiceProvider serviceProvider,
        [Description("The configuration key to set")] string key,
        [Description("The value to store")] string value)
    {
        var repo = serviceProvider.GetRequiredService<AppConfigRepository>();
        await repo.SetAsync(key, value);
        return JsonSerializer.Serialize(new { key, value, success = true });
    }

    [McpServerTool, Description("Get the current toolkit configuration settings as JSON")]
    public static async Task<string> get_toolkit_config(
        IServiceProvider serviceProvider)
    {
        var settings = serviceProvider.GetRequiredService<ToolkitSettings>();
        await Task.CompletedTask;
        return JsonSerializer.Serialize(settings);
    }

    [McpServerTool, Description("Check if the toolkit has finished initializing and is ready to use. Returns true only after database, networks, and settings are fully loaded. Call this before using other tools to ensure the toolkit is ready.")]
    public static async Task<string> is_toolkit_ready(
        IServiceProvider serviceProvider)
    {
        var readiness = serviceProvider.GetRequiredService<ToolkitReadiness>();
        await Task.CompletedTask;
        return JsonSerializer.Serialize(new
        {
            ready = readiness.IsReady,
            startedAt = readiness.StartedAt,
            readyAt = readiness.ReadyAt,
            uptimeSeconds = readiness.IsReady
                ? (DateTime.UtcNow - readiness.ReadyAt!.Value).TotalSeconds
                : (double?)null
        });
    }
}
