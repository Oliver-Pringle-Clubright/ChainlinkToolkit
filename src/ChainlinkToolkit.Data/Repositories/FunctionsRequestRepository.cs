using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public record FunctionsRequestRecord(
    int Id, string RequestId, long SubscriptionId, string? Source,
    string Status, string? Response, int ChainId, DateTime CreatedAt);

public class FunctionsRequestRepository
{
    private readonly SqlConnectionFactory _factory;

    public FunctionsRequestRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task InsertAsync(
        string requestId, long subscriptionId, string? source, string status, int chainId)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"INSERT INTO FunctionsRequests (RequestId, SubscriptionId, Source, Status, ChainId, CreatedAt)
              VALUES (@RequestId, @SubscriptionId, @Source, @Status, @ChainId, SYSUTCDATETIME())");

        cmd.Parameters.AddWithValue("@RequestId", requestId);
        cmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
        cmd.Parameters.AddWithValue("@Source", (object?)source ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateResponseAsync(string requestId, string status, string? response)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"UPDATE FunctionsRequests SET Status = @Status, Response = @Response
              WHERE RequestId = @RequestId");

        cmd.Parameters.AddWithValue("@RequestId", requestId);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@Response", (object?)response ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<FunctionsRequestRecord?> GetByRequestIdAsync(string requestId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT Id, RequestId, SubscriptionId, Source, Status, Response, ChainId, CreatedAt
              FROM FunctionsRequests WHERE RequestId = @RequestId");
        cmd.Parameters.AddWithValue("@RequestId", requestId);

        using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new FunctionsRequestRecord(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt64(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetInt32(6),
                reader.GetDateTime(7));
        }

        return null;
    }

    public async Task<List<FunctionsRequestRecord>> GetRecentAsync(int limit = 50)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT TOP(@Limit) Id, RequestId, SubscriptionId, Source, Status, Response, ChainId, CreatedAt
              FROM FunctionsRequests
              ORDER BY CreatedAt DESC");
        cmd.Parameters.AddWithValue("@Limit", limit);

        using var reader = await cmd.ExecuteReaderAsync();
        var requests = new List<FunctionsRequestRecord>();

        while (await reader.ReadAsync())
        {
            requests.Add(new FunctionsRequestRecord(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt64(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetInt32(6),
                reader.GetDateTime(7)));
        }

        return requests;
    }
}
