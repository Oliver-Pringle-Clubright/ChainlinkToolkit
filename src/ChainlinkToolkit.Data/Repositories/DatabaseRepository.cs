using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class DatabaseRepository
{
    private readonly SqlConnectionFactory _factory;
    private readonly ToolkitSettings _settings;
    private readonly string _databaseName;

    public DatabaseRepository(SqlConnectionFactory factory, ToolkitSettings settings)
    {
        _factory = factory;
        _settings = settings;
        var csBuilder = new SqlConnectionStringBuilder(settings.SqlConnectionString);
        _databaseName = csBuilder.InitialCatalog;
    }

    public async Task<BackupResult> BackupAsync(string? outputPath = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(outputPath))
            {
                var backupDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ChainlinkToolkit",
                    "backups");
                Directory.CreateDirectory(backupDir);
                var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
                outputPath = Path.Combine(backupDir, $"ChainlinkToolkit_{timestamp}.bak");
            }
            else
            {
                var dir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
            }

            using var conn = CreateMasterConnection();
            await conn.OpenAsync();

            var sql = $"BACKUP DATABASE [{_databaseName}] TO DISK = @Path";
            using var cmd = new SqlCommand(sql, conn);
            cmd.CommandTimeout = 300; // backups can take a while
            cmd.Parameters.AddWithValue("@Path", outputPath);
            await cmd.ExecuteNonQueryAsync();

            var fileInfo = new FileInfo(outputPath);
            return new BackupResult(
                Success: true,
                BackupPath: outputPath,
                FileSizeBytes: fileInfo.Exists ? fileInfo.Length : 0,
                BackupDate: DateTime.UtcNow,
                Error: null);
        }
        catch (Exception ex)
        {
            return new BackupResult(
                Success: false,
                BackupPath: outputPath,
                FileSizeBytes: 0,
                BackupDate: DateTime.UtcNow,
                Error: ex.Message);
        }
    }

    public async Task<BackupResult> RestoreAsync(string backupPath)
    {
        try
        {
            if (!File.Exists(backupPath))
            {
                return new BackupResult(
                    Success: false,
                    BackupPath: backupPath,
                    FileSizeBytes: 0,
                    BackupDate: DateTime.UtcNow,
                    Error: $"Backup file not found: {backupPath}");
            }

            using var conn = CreateMasterConnection();
            await conn.OpenAsync();

            // Set database to single-user mode to disconnect all other sessions
            var setSingleUser = $"ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE";
            using (var cmd = new SqlCommand(setSingleUser, conn))
            {
                cmd.CommandTimeout = 60;
                await cmd.ExecuteNonQueryAsync();
            }

            try
            {
                // Restore the database
                var restoreSql = $"RESTORE DATABASE [{_databaseName}] FROM DISK = @Path WITH REPLACE";
                using (var cmd = new SqlCommand(restoreSql, conn))
                {
                    cmd.CommandTimeout = 300;
                    cmd.Parameters.AddWithValue("@Path", backupPath);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
            finally
            {
                // Always set back to multi-user mode
                var setMultiUser = $"ALTER DATABASE [{_databaseName}] SET MULTI_USER";
                using var cmd = new SqlCommand(setMultiUser, conn);
                cmd.CommandTimeout = 60;
                await cmd.ExecuteNonQueryAsync();
            }

            var fileInfo = new FileInfo(backupPath);
            return new BackupResult(
                Success: true,
                BackupPath: backupPath,
                FileSizeBytes: fileInfo.Length,
                BackupDate: DateTime.UtcNow,
                Error: null);
        }
        catch (Exception ex)
        {
            // Attempt to restore multi-user mode in case of failure
            try
            {
                using var conn = CreateMasterConnection();
                await conn.OpenAsync();
                var setMultiUser = $"ALTER DATABASE [{_databaseName}] SET MULTI_USER";
                using var cmd = new SqlCommand(setMultiUser, conn);
                cmd.CommandTimeout = 60;
                await cmd.ExecuteNonQueryAsync();
            }
            catch
            {
                // Best effort — don't mask the original exception
            }

            return new BackupResult(
                Success: false,
                BackupPath: backupPath,
                FileSizeBytes: 0,
                BackupDate: DateTime.UtcNow,
                Error: ex.Message);
        }
    }

    public async Task<DatabaseInfo> GetDatabaseInfoAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        // Get database size from sys.database_files
        long sizeBytes = 0;
        using (var cmd = _factory.CreateCommand(conn,
            "SELECT SUM(CAST(size AS BIGINT) * 8 * 1024) FROM sys.database_files"))
        {
            var result = await cmd.ExecuteScalarAsync();
            if (result != null && result != DBNull.Value)
                sizeBytes = Convert.ToInt64(result);
        }

        // Get table names from INFORMATION_SCHEMA.TABLES
        var tableNames = new List<string>();
        using (var cmd = _factory.CreateCommand(conn,
            "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME"))
        {
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                tableNames.Add(reader.GetString(0));
        }

        // Get row count for each table
        var tableRowCounts = new Dictionary<string, int>();
        foreach (var table in tableNames)
        {
            // Use QUOTENAME to safely escape table names
            using var cmd = _factory.CreateCommand(conn,
                $"SELECT COUNT(*) FROM {QuoteName(table)}");
            var count = await cmd.ExecuteScalarAsync();
            tableRowCounts[table] = count != null && count != DBNull.Value ? Convert.ToInt32(count) : 0;
        }

        // Get last backup date from msdb
        DateTime? lastBackupDate = null;
        try
        {
            using var masterConn = CreateMasterConnection();
            await masterConn.OpenAsync();

            // Switch to msdb context to query backupset
            using var cmd = new SqlCommand(
                @"SELECT MAX(backup_finish_date)
                  FROM msdb.dbo.backupset
                  WHERE database_name = @DatabaseName AND type = 'D'",
                masterConn);
            cmd.CommandTimeout = _factory.DefaultCommandTimeout;
            cmd.Parameters.AddWithValue("@DatabaseName", _databaseName);

            var result = await cmd.ExecuteScalarAsync();
            if (result != null && result != DBNull.Value)
                lastBackupDate = (DateTime)result;
        }
        catch
        {
            // msdb may not be accessible (e.g., LocalDB limited permissions) — skip gracefully
        }

        return new DatabaseInfo(
            DatabaseName: _databaseName,
            SizeBytes: sizeBytes,
            TableCount: tableNames.Count,
            LastBackupDate: lastBackupDate,
            TableRowCounts: tableRowCounts);
    }

    private SqlConnection CreateMasterConnection()
    {
        var csBuilder = new SqlConnectionStringBuilder(_settings.SqlConnectionString);
        csBuilder.InitialCatalog = "master";
        return new SqlConnection(csBuilder.ConnectionString);
    }

    private static string QuoteName(string identifier)
    {
        // Equivalent to SQL Server QUOTENAME — wraps in brackets and escapes embedded ]
        return "[" + identifier.Replace("]", "]]") + "]";
    }
}
