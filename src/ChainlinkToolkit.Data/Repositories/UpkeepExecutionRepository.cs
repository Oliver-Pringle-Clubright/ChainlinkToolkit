using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class UpkeepExecutionRepository
{
    private readonly SqlConnectionFactory _factory;

    public UpkeepExecutionRepository(SqlConnectionFactory factory) => _factory = factory;

    /// <summary>
    /// Inserts an execution record only if a record with the same TxHash and ChainId does not already exist.
    /// </summary>
    public async Task InsertIfNotExistsAsync(UpkeepExecutionRecord record)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"IF NOT EXISTS (SELECT 1 FROM UpkeepExecutions WHERE TxHash = @TxHash AND ChainId = @ChainId)
              INSERT INTO UpkeepExecutions (UpkeepId, ChainId, TxHash, BlockNumber, GasUsed, Success, FailureReason, ExecutedAt)
              VALUES (@UpkeepId, @ChainId, @TxHash, @BlockNumber, @GasUsed, @Success, @FailureReason, @ExecutedAt)");

        cmd.Parameters.AddWithValue("@UpkeepId", record.UpkeepId);
        cmd.Parameters.AddWithValue("@ChainId", record.ChainId);
        cmd.Parameters.AddWithValue("@TxHash", record.TxHash);
        cmd.Parameters.AddWithValue("@BlockNumber", record.BlockNumber);
        cmd.Parameters.AddWithValue("@GasUsed", record.GasUsed);
        cmd.Parameters.AddWithValue("@Success", record.Success);
        cmd.Parameters.AddWithValue("@FailureReason", (object?)record.FailureReason ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ExecutedAt", record.ExecutedAt);

        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Returns execution records for a specific upkeep, ordered by block number descending.
    /// </summary>
    public async Task<List<UpkeepExecutionRecord>> GetByUpkeepIdAsync(string upkeepId, int chainId, int limit = 50)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT TOP (@Limit) UpkeepId, ChainId, TxHash, BlockNumber, GasUsed, Success, FailureReason, ExecutedAt
              FROM UpkeepExecutions
              WHERE UpkeepId = @UpkeepId AND ChainId = @ChainId
              ORDER BY BlockNumber DESC");

        cmd.Parameters.AddWithValue("@UpkeepId", upkeepId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@Limit", limit);

        using var reader = await cmd.ExecuteReaderAsync();
        var records = new List<UpkeepExecutionRecord>();

        while (await reader.ReadAsync())
        {
            records.Add(new UpkeepExecutionRecord(
                reader.GetString(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetInt64(3),
                reader.GetInt64(4),
                reader.GetBoolean(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.GetDateTime(7)));
        }

        return records;
    }

    /// <summary>
    /// Returns aggregate statistics for a specific upkeep: total executions, success count, failure count, and total gas used.
    /// </summary>
    public async Task<(int TotalExecutions, int SuccessCount, int FailureCount, long TotalGasUsed)> GetAnalyticsAggregateAsync(
        string upkeepId, int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT
                  COUNT(*) AS TotalExecutions,
                  SUM(CASE WHEN Success = 1 THEN 1 ELSE 0 END) AS SuccessCount,
                  SUM(CASE WHEN Success = 0 THEN 1 ELSE 0 END) AS FailureCount,
                  ISNULL(SUM(GasUsed), 0) AS TotalGasUsed
              FROM UpkeepExecutions
              WHERE UpkeepId = @UpkeepId AND ChainId = @ChainId");

        cmd.Parameters.AddWithValue("@UpkeepId", upkeepId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return (
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetInt64(3));
        }

        return (0, 0, 0, 0);
    }

    /// <summary>
    /// Returns the highest block number recorded for a specific upkeep, used for incremental sync.
    /// </summary>
    public async Task<long?> GetLatestBlockAsync(string upkeepId, int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT MAX(BlockNumber) FROM UpkeepExecutions
              WHERE UpkeepId = @UpkeepId AND ChainId = @ChainId");

        cmd.Parameters.AddWithValue("@UpkeepId", upkeepId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        var result = await cmd.ExecuteScalarAsync();
        if (result is null || result == DBNull.Value)
            return null;

        return (long)result;
    }
}
