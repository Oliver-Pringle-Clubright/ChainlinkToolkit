using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public record SubscriptionRecord(int Id, long SubscriptionId, string Owner, decimal LinkBalance, int ChainId, DateTime LastChecked, string? Email = null, string? ProjectName = null);

public class SubscriptionRepository
{
    private readonly SqlConnectionFactory _factory;

    public SubscriptionRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task UpsertAsync(long subscriptionId, string owner, decimal linkBalance, int chainId, string? email = null, string? projectName = null)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"MERGE Subscriptions AS target
              USING (SELECT @SubscriptionId AS SubscriptionId, @ChainId AS ChainId) AS source
              ON target.SubscriptionId = source.SubscriptionId AND target.ChainId = source.ChainId
              WHEN MATCHED THEN
                  UPDATE SET Owner = @Owner, LinkBalance = @LinkBalance, LastChecked = SYSUTCDATETIME(),
                             Email = COALESCE(@Email, Email), ProjectName = COALESCE(@ProjectName, ProjectName)
              WHEN NOT MATCHED THEN
                  INSERT (SubscriptionId, Owner, LinkBalance, ChainId, LastChecked, Email, ProjectName)
                  VALUES (@SubscriptionId, @Owner, @LinkBalance, @ChainId, SYSUTCDATETIME(), @Email, @ProjectName);");

        cmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
        cmd.Parameters.AddWithValue("@Owner", owner);
        cmd.Parameters.AddWithValue("@LinkBalance", linkBalance);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@Email", (object?)email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ProjectName", (object?)projectName ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<SubscriptionRecord>> GetAllAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT Id, SubscriptionId, Owner, LinkBalance, ChainId, LastChecked, Email, ProjectName
              FROM Subscriptions
              ORDER BY SubscriptionId");

        return await ReadRecordsAsync(cmd);
    }

    public async Task<List<SubscriptionRecord>> GetAllAsync(int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT Id, SubscriptionId, Owner, LinkBalance, ChainId, LastChecked, Email, ProjectName
              FROM Subscriptions
              WHERE ChainId = @ChainId
              ORDER BY SubscriptionId");

        cmd.Parameters.AddWithValue("@ChainId", chainId);

        return await ReadRecordsAsync(cmd);
    }

    public async Task<SubscriptionRecord?> GetBySubscriptionIdAsync(long subscriptionId, int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT Id, SubscriptionId, Owner, LinkBalance, ChainId, LastChecked, Email, ProjectName
              FROM Subscriptions
              WHERE SubscriptionId = @SubscriptionId AND ChainId = @ChainId");

        cmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadRecord(reader) : null;
    }

    public async Task<SubscriptionRecord?> GetByIdAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT Id, SubscriptionId, Owner, LinkBalance, ChainId, LastChecked, Email, ProjectName
              FROM Subscriptions
              WHERE Id = @Id");

        cmd.Parameters.AddWithValue("@Id", id);

        using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadRecord(reader) : null;
    }

    public async Task DeleteAsync(int id)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        // Remove project links first (FK constraint)
        using var linkCmd = _factory.CreateCommand(conn,
            "DELETE FROM Projects_ChainLinkSubscriptions WHERE SubscriptionId = @Id");
        linkCmd.Parameters.AddWithValue("@Id", id);
        await linkCmd.ExecuteNonQueryAsync();

        using var cmd = _factory.CreateCommand(conn, "DELETE FROM Subscriptions WHERE Id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    private static SubscriptionRecord ReadRecord(SqlDataReader reader) =>
        new(reader.GetInt32(0),
            reader.GetInt64(1),
            reader.GetString(2),
            reader.GetDecimal(3),
            reader.GetInt32(4),
            reader.GetDateTime(5),
            reader.IsDBNull(6) ? null : reader.GetString(6),
            reader.IsDBNull(7) ? null : reader.GetString(7));

    private static async Task<List<SubscriptionRecord>> ReadRecordsAsync(SqlCommand cmd)
    {
        using var reader = await cmd.ExecuteReaderAsync();
        var list = new List<SubscriptionRecord>();
        while (await reader.ReadAsync())
            list.Add(ReadRecord(reader));
        return list;
    }
}
