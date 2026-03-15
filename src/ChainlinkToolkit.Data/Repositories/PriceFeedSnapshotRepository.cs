using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class PriceFeedSnapshotRepository
{
    private readonly SqlConnectionFactory _factory;

    public PriceFeedSnapshotRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task InsertAsync(string pair, string feedAddress, decimal price, long roundId, int chainId)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"INSERT INTO PriceFeedSnapshots (Pair, FeedAddress, Price, RoundId, ChainId, CapturedAt)
              VALUES (@Pair, @FeedAddress, @Price, @RoundId, @ChainId, SYSUTCDATETIME())");

        cmd.Parameters.AddWithValue("@Pair", pair);
        cmd.Parameters.AddWithValue("@FeedAddress", feedAddress);
        cmd.Parameters.AddWithValue("@Price", price);
        cmd.Parameters.AddWithValue("@RoundId", roundId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<PriceFeedSnapshot>> GetHistoryAsync(string pair, int chainId, int limit = 100)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT TOP(@Limit) Id, Pair, FeedAddress, Price, RoundId, ChainId, CapturedAt
              FROM PriceFeedSnapshots
              WHERE Pair = @Pair AND ChainId = @ChainId
              ORDER BY CapturedAt DESC");

        cmd.Parameters.AddWithValue("@Pair", pair);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@Limit", limit);

        using var reader = await cmd.ExecuteReaderAsync();
        var snapshots = new List<PriceFeedSnapshot>();

        while (await reader.ReadAsync())
        {
            snapshots.Add(new PriceFeedSnapshot(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3),
                reader.GetInt64(4),
                reader.GetInt32(5),
                reader.GetDateTime(6)));
        }

        return snapshots;
    }
}
