using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public record AutomationUpkeepRecord(
    int Id, string UpkeepId, string Target, decimal Balance,
    string Admin, bool Paused, int ChainId, DateTime LastChecked);

public class AutomationUpkeepRepository
{
    private readonly SqlConnectionFactory _factory;

    public AutomationUpkeepRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task UpsertAsync(
        string upkeepId, string target, decimal balance,
        string admin, bool paused, int chainId)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"MERGE AutomationUpkeeps AS target
              USING (SELECT @UpkeepId AS UpkeepId, @ChainId AS ChainId) AS source
              ON target.UpkeepId = source.UpkeepId AND target.ChainId = source.ChainId
              WHEN MATCHED THEN
                  UPDATE SET Target = @Target, Balance = @Balance, Admin = @Admin,
                             Paused = @Paused, LastChecked = SYSUTCDATETIME()
              WHEN NOT MATCHED THEN
                  INSERT (UpkeepId, Target, Balance, Admin, Paused, ChainId, LastChecked)
                  VALUES (@UpkeepId, @Target, @Balance, @Admin, @Paused, @ChainId, SYSUTCDATETIME());");

        cmd.Parameters.AddWithValue("@UpkeepId", upkeepId);
        cmd.Parameters.AddWithValue("@Target", target);
        cmd.Parameters.AddWithValue("@Balance", balance);
        cmd.Parameters.AddWithValue("@Admin", admin);
        cmd.Parameters.AddWithValue("@Paused", paused);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<AutomationUpkeepRecord?> GetByUpkeepIdAsync(string upkeepId, int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT Id, UpkeepId, Target, Balance, Admin, Paused, ChainId, LastChecked
              FROM AutomationUpkeeps
              WHERE UpkeepId = @UpkeepId AND ChainId = @ChainId");

        cmd.Parameters.AddWithValue("@UpkeepId", upkeepId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new AutomationUpkeepRecord(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3),
                reader.GetString(4),
                reader.GetBoolean(5),
                reader.GetInt32(6),
                reader.GetDateTime(7));
        }

        return null;
    }

    public async Task<List<AutomationUpkeepRecord>> GetAllAsync(int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT Id, UpkeepId, Target, Balance, Admin, Paused, ChainId, LastChecked
              FROM AutomationUpkeeps
              WHERE ChainId = @ChainId
              ORDER BY UpkeepId");

        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();
        var upkeeps = new List<AutomationUpkeepRecord>();

        while (await reader.ReadAsync())
        {
            upkeeps.Add(new AutomationUpkeepRecord(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3),
                reader.GetString(4),
                reader.GetBoolean(5),
                reader.GetInt32(6),
                reader.GetDateTime(7)));
        }

        return upkeeps;
    }
}
