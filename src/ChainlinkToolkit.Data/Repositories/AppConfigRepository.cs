using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class AppConfigRepository
{
    private readonly SqlConnectionFactory _factory;

    public AppConfigRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<string?> GetAsync(string key)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Value FROM AppConfig WHERE [Key] = @Key");
        cmd.Parameters.AddWithValue("@Key", key);

        var result = await cmd.ExecuteScalarAsync();
        return result == DBNull.Value ? null : result as string;
    }

    public async Task SetAsync(string key, string? value)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"MERGE AppConfig AS target
              USING (SELECT @Key AS [Key]) AS source
              ON target.[Key] = source.[Key]
              WHEN MATCHED THEN
                  UPDATE SET Value = @Value, UpdatedAt = SYSUTCDATETIME()
              WHEN NOT MATCHED THEN
                  INSERT ([Key], Value, UpdatedAt)
                  VALUES (@Key, @Value, SYSUTCDATETIME());");

        cmd.Parameters.AddWithValue("@Key", key);
        cmd.Parameters.AddWithValue("@Value", (object?)value ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<Dictionary<string, string>> GetAllAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT [Key], Value FROM AppConfig ORDER BY [Key]");

        using var reader = await cmd.ExecuteReaderAsync();
        var config = new Dictionary<string, string>();

        while (await reader.ReadAsync())
        {
            var key = reader.GetString(0);
            var value = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
            config[key] = value;
        }

        return config;
    }
}
