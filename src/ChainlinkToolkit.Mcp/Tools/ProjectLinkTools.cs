using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class ProjectLinkTools
{
    // ── VRF Subscription Links ───────────────────────────────────────

    [McpServerTool, Description("List VRF subscription links for a project")]
    public static async Task<string> list_project_vrf_links(
        IServiceProvider serviceProvider,
        [Description("The database ID of the project")] int projectId)
    {
        var repo = serviceProvider.GetRequiredService<ProjectVrfSubscriptionRepository>();
        var links = await repo.GetByProjectIdAsync(projectId);
        return JsonSerializer.Serialize(links);
    }

    [McpServerTool, Description("Link a VRF subscription to a project")]
    public static async Task<string> add_project_vrf_link(
        IServiceProvider serviceProvider,
        [Description("The database ID of the project")] int projectId,
        [Description("The chain ID for this subscription link")] int chainId,
        [Description("A descriptive name for this link")] string name,
        [Description("Optional database ID of the VRF subscription to link (from VrfSubscriptions table)")] int? vrfSubscriptionId = null)
    {
        var repo = serviceProvider.GetRequiredService<ProjectVrfSubscriptionRepository>();
        var id = await repo.InsertAsync(projectId, chainId, name, vrfSubscriptionId);
        return JsonSerializer.Serialize(new { id, projectId, chainId, name, vrfSubscriptionId, success = true });
    }

    [McpServerTool, Description("Update a VRF subscription link for a project")]
    public static async Task<string> update_project_vrf_link(
        IServiceProvider serviceProvider,
        [Description("The database ID of the link to update")] int id,
        [Description("The chain ID for this subscription link")] int chainId,
        [Description("A descriptive name for this link")] string name,
        [Description("Optional database ID of the VRF subscription to link")] int? vrfSubscriptionId = null)
    {
        var repo = serviceProvider.GetRequiredService<ProjectVrfSubscriptionRepository>();
        await repo.UpdateAsync(id, chainId, name, vrfSubscriptionId);
        return JsonSerializer.Serialize(new { id, updated = true });
    }

    [McpServerTool, Description("Delete a VRF subscription link from a project")]
    public static async Task<string> delete_project_vrf_link(
        IServiceProvider serviceProvider,
        [Description("The database ID of the link to delete")] int id)
    {
        var repo = serviceProvider.GetRequiredService<ProjectVrfSubscriptionRepository>();
        await repo.DeleteAsync(id);
        return JsonSerializer.Serialize(new { id, deleted = true });
    }

    // ── Functions Subscription Links ─────────────────────────────────

    [McpServerTool, Description("List Functions subscription links for a project")]
    public static async Task<string> list_project_functions_links(
        IServiceProvider serviceProvider,
        [Description("The database ID of the project")] int projectId)
    {
        var repo = serviceProvider.GetRequiredService<ProjectSubscriptionRepository>();
        var links = await repo.GetByProjectIdAsync(projectId);
        return JsonSerializer.Serialize(links);
    }

    [McpServerTool, Description("Link a Functions subscription to a project")]
    public static async Task<string> add_project_functions_link(
        IServiceProvider serviceProvider,
        [Description("The database ID of the project")] int projectId,
        [Description("The chain ID for this subscription link")] int chainId,
        [Description("A descriptive name for this link")] string name,
        [Description("Optional database ID of the Functions subscription to link (from Subscriptions table)")] int? subscriptionId = null)
    {
        var repo = serviceProvider.GetRequiredService<ProjectSubscriptionRepository>();
        var id = await repo.InsertAsync(projectId, chainId, name, subscriptionId);
        return JsonSerializer.Serialize(new { id, projectId, chainId, name, subscriptionId, success = true });
    }

    [McpServerTool, Description("Update a Functions subscription link for a project")]
    public static async Task<string> update_project_functions_link(
        IServiceProvider serviceProvider,
        [Description("The database ID of the link to update")] int id,
        [Description("The chain ID for this subscription link")] int chainId,
        [Description("A descriptive name for this link")] string name,
        [Description("Optional database ID of the Functions subscription to link")] int? subscriptionId = null)
    {
        var repo = serviceProvider.GetRequiredService<ProjectSubscriptionRepository>();
        await repo.UpdateAsync(id, chainId, name, subscriptionId);
        return JsonSerializer.Serialize(new { id, updated = true });
    }

    [McpServerTool, Description("Delete a Functions subscription link from a project")]
    public static async Task<string> delete_project_functions_link(
        IServiceProvider serviceProvider,
        [Description("The database ID of the link to delete")] int id)
    {
        var repo = serviceProvider.GetRequiredService<ProjectSubscriptionRepository>();
        await repo.DeleteAsync(id);
        return JsonSerializer.Serialize(new { id, deleted = true });
    }

    // ── Subscription Queries ─────────────────────────────────────────

    [McpServerTool, Description("List all cached Functions subscriptions from the database")]
    public static async Task<string> list_functions_subscriptions(
        IServiceProvider serviceProvider)
    {
        var repo = serviceProvider.GetRequiredService<SubscriptionRepository>();
        var subs = await repo.GetAllAsync();
        return JsonSerializer.Serialize(subs);
    }

    [McpServerTool, Description("List all cached VRF subscriptions from the database, optionally filtered by chain")]
    public static async Task<string> list_vrf_subscriptions(
        IServiceProvider serviceProvider,
        [Description("Optional chain ID to filter by")] int? chainId = null)
    {
        var repo = serviceProvider.GetRequiredService<VrfSubscriptionRepository>();
        var subs = chainId.HasValue
            ? await repo.GetAllAsync(chainId.Value)
            : await repo.GetAllAsync();
        return JsonSerializer.Serialize(subs);
    }
}
