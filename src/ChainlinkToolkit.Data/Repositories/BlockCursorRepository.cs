using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class BlockCursorRepository
{
    private readonly SqlConnectionFactory _factory;

    public BlockCursorRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<long?> GetLastBlockAsync(int chainId, string contractAddress, string eventName)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT LastBlock FROM BlockCursors
              WHERE ChainId = @ChainId AND ContractAddress = @ContractAddress AND EventName = @EventName");

        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@ContractAddress", contractAddress);
        cmd.Parameters.AddWithValue("@EventName", eventName);

        var result = await cmd.ExecuteScalarAsync();
        if (result is null || result == DBNull.Value)
            return null;

        return (long)result;
    }

    public async Task SetLastBlockAsync(int chainId, string contractAddress, string eventName, long blockNumber)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"MERGE BlockCursors AS target
              USING (SELECT @ChainId AS ChainId, @ContractAddress AS ContractAddress, @EventName AS EventName) AS source
              ON target.ChainId = source.ChainId
                 AND target.ContractAddress = source.ContractAddress
                 AND target.EventName = source.EventName
              WHEN MATCHED THEN
                  UPDATE SET LastBlock = @LastBlock, UpdatedAt = SYSUTCDATETIME()
              WHEN NOT MATCHED THEN
                  INSERT (ChainId, ContractAddress, EventName, LastBlock, UpdatedAt)
                  VALUES (@ChainId, @ContractAddress, @EventName, @LastBlock, SYSUTCDATETIME());");

        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@ContractAddress", contractAddress);
        cmd.Parameters.AddWithValue("@EventName", eventName);
        cmd.Parameters.AddWithValue("@LastBlock", blockNumber);

        await cmd.ExecuteNonQueryAsync();
    }
}
