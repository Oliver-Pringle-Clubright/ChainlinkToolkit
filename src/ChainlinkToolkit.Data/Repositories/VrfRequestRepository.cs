using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class VrfRequestRepository
{
    private readonly SqlConnectionFactory _factory;

    public VrfRequestRepository(SqlConnectionFactory factory) => _factory = factory;

    public async Task UpsertAsync(VrfRequestHistoryEntry entry)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"MERGE VrfRequests AS target
              USING (SELECT @RequestId AS RequestId, @ChainId AS ChainId) AS source
              ON target.RequestId = source.RequestId AND target.ChainId = source.ChainId
              WHEN MATCHED THEN
                  UPDATE SET SubscriptionId = @SubscriptionId, Status = @Status, NumWords = @NumWords,
                             KeyHash = @KeyHash, TxHash = @TxHash, RequestedAt = @RequestedAt,
                             FulfilledAt = @FulfilledAt, FulfillmentTxHash = @FulfillmentTxHash,
                             ErrorMessage = @ErrorMessage
              WHEN NOT MATCHED THEN
                  INSERT (RequestId, SubscriptionId, ChainId, Status, NumWords, KeyHash, TxHash,
                          RequestedAt, FulfilledAt, FulfillmentTxHash, ErrorMessage)
                  VALUES (@RequestId, @SubscriptionId, @ChainId, @Status, @NumWords, @KeyHash, @TxHash,
                          @RequestedAt, @FulfilledAt, @FulfillmentTxHash, @ErrorMessage);");

        cmd.Parameters.AddWithValue("@RequestId", entry.RequestId);
        cmd.Parameters.AddWithValue("@SubscriptionId", entry.SubscriptionId);
        cmd.Parameters.AddWithValue("@ChainId", entry.ChainId);
        cmd.Parameters.AddWithValue("@Status", entry.Status);
        cmd.Parameters.AddWithValue("@NumWords", (int)entry.NumWords);
        cmd.Parameters.AddWithValue("@KeyHash", (object?)entry.KeyHash ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@TxHash", (object?)entry.TxHash ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@RequestedAt", entry.RequestedAt);
        cmd.Parameters.AddWithValue("@FulfilledAt", (object?)entry.FulfilledAt ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@FulfillmentTxHash", (object?)entry.FulfillmentTxHash ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ErrorMessage", (object?)entry.ErrorMessage ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateStatusAsync(string requestId, int chainId, string status,
        DateTime? fulfilledAt, string? fulfillmentTxHash, string? error)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"UPDATE VrfRequests
              SET Status = @Status, FulfilledAt = @FulfilledAt,
                  FulfillmentTxHash = @FulfillmentTxHash, ErrorMessage = @ErrorMessage
              WHERE RequestId = @RequestId AND ChainId = @ChainId");

        cmd.Parameters.AddWithValue("@RequestId", requestId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@FulfilledAt", (object?)fulfilledAt ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@FulfillmentTxHash", (object?)fulfillmentTxHash ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ErrorMessage", (object?)error ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<VrfRequestHistoryEntry?> GetByRequestIdAsync(string requestId, int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            $"SELECT {SelectColumns} FROM VrfRequests WHERE RequestId = @RequestId AND ChainId = @ChainId");

        cmd.Parameters.AddWithValue("@RequestId", requestId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadEntry(reader) : null;
    }

    public async Task<List<VrfRequestHistoryEntry>> GetBySubscriptionIdAsync(
        string subscriptionId, int chainId, int limit = 50)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            $@"SELECT TOP(@Limit) {SelectColumns}
               FROM VrfRequests
               WHERE SubscriptionId = @SubscriptionId AND ChainId = @ChainId
               ORDER BY RequestedAt DESC");

        cmd.Parameters.AddWithValue("@Limit", limit);
        cmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        return await ReadListAsync(cmd);
    }

    public async Task<List<VrfRequestHistoryEntry>> GetRecentAsync(int limit = 50)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            $@"SELECT TOP(@Limit) {SelectColumns}
               FROM VrfRequests
               ORDER BY RequestedAt DESC");

        cmd.Parameters.AddWithValue("@Limit", limit);

        return await ReadListAsync(cmd);
    }

    public async Task<int> CountByStatusAsync(string status)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT COUNT(*) FROM VrfRequests WHERE Status = @Status");
        cmd.Parameters.AddWithValue("@Status", status);

        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<int> CountAllAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn, "SELECT COUNT(*) FROM VrfRequests");
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private const string SelectColumns =
        "RequestId, SubscriptionId, ChainId, Status, NumWords, KeyHash, TxHash, " +
        "RequestedAt, FulfilledAt, FulfillmentTxHash, ErrorMessage";

    private static VrfRequestHistoryEntry ReadEntry(SqlDataReader reader)
    {
        return new VrfRequestHistoryEntry(
            reader.GetString(0),                                          // RequestId
            reader.GetString(1),                                          // SubscriptionId
            reader.GetInt32(2),                                           // ChainId
            reader.GetString(3),                                          // Status
            (uint)reader.GetInt32(4),                                     // NumWords
            reader.IsDBNull(5) ? null : reader.GetString(5),             // KeyHash
            reader.IsDBNull(6) ? null : reader.GetString(6),             // TxHash
            reader.GetDateTime(7),                                        // RequestedAt
            reader.IsDBNull(8) ? null : reader.GetDateTime(8),           // FulfilledAt
            reader.IsDBNull(9) ? null : reader.GetString(9),             // FulfillmentTxHash
            reader.IsDBNull(10) ? null : reader.GetString(10));          // ErrorMessage
    }

    private static async Task<List<VrfRequestHistoryEntry>> ReadListAsync(SqlCommand cmd)
    {
        using var reader = await cmd.ExecuteReaderAsync();
        var entries = new List<VrfRequestHistoryEntry>();
        while (await reader.ReadAsync())
            entries.Add(ReadEntry(reader));
        return entries;
    }
}
