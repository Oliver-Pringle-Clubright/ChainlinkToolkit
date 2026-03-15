using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public record VrfSubscriptionRecord(int Id, string SubscriptionId, string Owner, decimal LinkBalance, int ChainId, DateTime LastChecked, string? Email = null, string? ProjectName = null);

public class VrfSubscriptionRepository
{
    private readonly SqlConnectionFactory _factory;

    public VrfSubscriptionRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task UpsertAsync(string subscriptionId, string owner, decimal linkBalance, int chainId,
        string? email = null, string? projectName = null)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"MERGE VrfSubscriptions AS target
              USING (SELECT @SubscriptionId AS SubscriptionId, @ChainId AS ChainId) AS source
              ON target.SubscriptionId = source.SubscriptionId AND target.ChainId = source.ChainId
              WHEN MATCHED THEN
                  UPDATE SET Owner = @Owner, LinkBalance = @LinkBalance, LastChecked = SYSUTCDATETIME(),
                             Email = COALESCE(@Email, target.Email),
                             ProjectName = COALESCE(@ProjectName, target.ProjectName)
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

    private static VrfSubscriptionRecord ReadRecord(SqlDataReader reader)
    {
        return new VrfSubscriptionRecord(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetDecimal(3),
            reader.GetInt32(4),
            reader.GetDateTime(5),
            reader.IsDBNull(6) ? null : reader.GetString(6),
            reader.IsDBNull(7) ? null : reader.GetString(7));
    }

    private const string SelectColumns = "Id, SubscriptionId, Owner, LinkBalance, ChainId, LastChecked, Email, ProjectName";

    public async Task<VrfSubscriptionRecord?> GetBySubscriptionIdAsync(string subscriptionId, int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            $"SELECT {SelectColumns} FROM VrfSubscriptions WHERE SubscriptionId = @SubscriptionId AND ChainId = @ChainId");

        cmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadRecord(reader) : null;
    }

    public async Task<List<VrfSubscriptionRecord>> GetAllAsync(int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            $"SELECT {SelectColumns} FROM VrfSubscriptions WHERE ChainId = @ChainId ORDER BY SubscriptionId");
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();
        var subscriptions = new List<VrfSubscriptionRecord>();
        while (await reader.ReadAsync())
            subscriptions.Add(ReadRecord(reader));
        return subscriptions;
    }

    public async Task<List<VrfSubscriptionRecord>> GetAllAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            $"SELECT {SelectColumns} FROM VrfSubscriptions ORDER BY SubscriptionId");

        using var reader = await cmd.ExecuteReaderAsync();
        var subscriptions = new List<VrfSubscriptionRecord>();
        while (await reader.ReadAsync())
            subscriptions.Add(ReadRecord(reader));
        return subscriptions;
    }

    public async Task<VrfSubscriptionRecord?> GetByIdAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            $"SELECT {SelectColumns} FROM VrfSubscriptions WHERE Id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);

        using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadRecord(reader) : null;
    }

    public async Task DeleteAsync(int id)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        // Remove any project links first
        using var linkCmd = _factory.CreateCommand(conn,
            "DELETE FROM Projects_VRFSubscriptions WHERE VRFSubscriptionId = @Id");
        linkCmd.Parameters.AddWithValue("@Id", id);
        await linkCmd.ExecuteNonQueryAsync();

        using var cmd = _factory.CreateCommand(conn, "DELETE FROM VrfSubscriptions WHERE Id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }
}
