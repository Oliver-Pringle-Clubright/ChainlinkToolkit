using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class FunctionsTemplateTools
{
    [McpServerTool, Description("List all saved Chainlink Functions JavaScript source templates")]
    public static async Task<string> list_functions_templates(
        IServiceProvider serviceProvider)
    {
        var repo = serviceProvider.GetRequiredService<FunctionsTemplateRepository>();
        var templates = await repo.GetAllAsync();
        return JsonSerializer.Serialize(templates);
    }

    [McpServerTool, Description("Create a new Chainlink Functions JavaScript source template")]
    public static async Task<string> create_functions_template(
        IServiceProvider serviceProvider,
        [Description("Template name")] string name,
        [Description("JavaScript source code for the Functions request")] string sourceCode,
        [Description("Optional description of what the template does")] string? description = null,
        [Description("Optional default arguments as a JSON array string")] string? defaultArgs = null,
        [Description("Programming language (default: JavaScript)")] string language = "JavaScript")
    {
        var repo = serviceProvider.GetRequiredService<FunctionsTemplateRepository>();
        var id = await repo.InsertAsync(name, description, sourceCode, defaultArgs, language);
        return JsonSerializer.Serialize(new { id, name, success = true });
    }

    [McpServerTool, Description("Update an existing Chainlink Functions source template")]
    public static async Task<string> update_functions_template(
        IServiceProvider serviceProvider,
        [Description("The database ID of the template to update")] int id,
        [Description("Updated template name")] string name,
        [Description("Updated JavaScript source code")] string sourceCode,
        [Description("Updated description")] string? description = null,
        [Description("Updated default arguments as a JSON array string")] string? defaultArgs = null,
        [Description("Programming language (default: JavaScript)")] string language = "JavaScript")
    {
        var repo = serviceProvider.GetRequiredService<FunctionsTemplateRepository>();
        await repo.UpdateAsync(id, name, description, sourceCode, defaultArgs, language);
        return JsonSerializer.Serialize(new { id, name, updated = true });
    }

    [McpServerTool, Description("Delete a Chainlink Functions source template by its database ID")]
    public static async Task<string> delete_functions_template(
        IServiceProvider serviceProvider,
        [Description("The database ID of the template to delete")] int id)
    {
        var repo = serviceProvider.GetRequiredService<FunctionsTemplateRepository>();
        await repo.DeleteAsync(id);
        return JsonSerializer.Serialize(new { id, deleted = true });
    }
}
