using System.ComponentModel;
using System.Text.Json;
using ChainlinkToolkit.Data.Repositories;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace ChainlinkToolkit.Mcp.Tools;

[McpServerToolType]
public class DatabaseTools
{
    [McpServerTool, Description("Back up the ChainlinkToolkit database to a .bak file. If no output path is provided, the backup is saved to the default backups directory under AppData.")]
    public static async Task<string> backup_database(
        IServiceProvider serviceProvider,
        [Description("Optional file path for the backup .bak file. Defaults to %AppData%/ChainlinkToolkit/backups/ChainlinkToolkit_{timestamp}.bak")] string? outputPath = null)
    {
        var repo = serviceProvider.GetRequiredService<DatabaseRepository>();
        var result = await repo.BackupAsync(outputPath);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Restore the ChainlinkToolkit database from a .bak backup file. WARNING: This replaces ALL current data in the database with the backup contents. The database will be briefly set to single-user mode during the restore.")]
    public static async Task<string> restore_database(
        IServiceProvider serviceProvider,
        [Description("Full file path to the .bak backup file to restore from")] string backupPath)
    {
        var repo = serviceProvider.GetRequiredService<DatabaseRepository>();
        var result = await repo.RestoreAsync(backupPath);
        return JsonSerializer.Serialize(result);
    }

    [McpServerTool, Description("Get information about the ChainlinkToolkit database including size, table count, row counts per table, and last backup date.")]
    public static async Task<string> get_database_info(
        IServiceProvider serviceProvider)
    {
        var repo = serviceProvider.GetRequiredService<DatabaseRepository>();
        var info = await repo.GetDatabaseInfoAsync();
        return JsonSerializer.Serialize(info);
    }
}
