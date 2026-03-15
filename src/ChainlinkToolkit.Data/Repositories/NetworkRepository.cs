using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public record NetworkRecord(int Id, string Name, int ChainId, string RpcUrl, string? ConfigJson, bool IsEnabled);

public class NetworkRepository
{
    private readonly SqlConnectionFactory _factory;

    public NetworkRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<int> InsertAsync(string name, int chainId, string rpcUrl, string? configJson)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"INSERT INTO Networks (Name, ChainId, RpcUrl, ConfigJson, IsEnabled)
              VALUES (@Name, @ChainId, @RpcUrl, @ConfigJson, 1);
              SELECT CAST(SCOPE_IDENTITY() AS INT);");

        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@RpcUrl", rpcUrl);
        cmd.Parameters.AddWithValue("@ConfigJson", (object?)configJson ?? DBNull.Value);

        var result = await cmd.ExecuteScalarAsync();
        return (int)result!;
    }

    public async Task<List<NetworkRecord>> GetAllAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Id, Name, ChainId, RpcUrl, ConfigJson, IsEnabled FROM Networks ORDER BY Name");

        using var reader = await cmd.ExecuteReaderAsync();
        var networks = new List<NetworkRecord>();

        while (await reader.ReadAsync())
        {
            networks.Add(new NetworkRecord(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetBoolean(5)));
        }

        return networks;
    }

    public async Task<NetworkRecord?> GetByChainIdAsync(int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Id, Name, ChainId, RpcUrl, ConfigJson, IsEnabled FROM Networks WHERE ChainId = @ChainId");
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new NetworkRecord(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetBoolean(5));
        }

        return null;
    }

    public async Task UpdateAsync(int chainId, string rpcUrl, string? configJson)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"UPDATE Networks SET RpcUrl = @RpcUrl, ConfigJson = @ConfigJson
              WHERE ChainId = @ChainId");

        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@RpcUrl", rpcUrl);
        cmd.Parameters.AddWithValue("@ConfigJson", (object?)configJson ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpsertAsync(string name, int chainId, string rpcUrl, string? configJson, bool isEnabled)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"MERGE Networks AS target
              USING (SELECT @ChainId AS ChainId) AS source
              ON target.ChainId = source.ChainId
              WHEN MATCHED THEN
                  UPDATE SET Name = @Name, RpcUrl = @RpcUrl, ConfigJson = @ConfigJson, IsEnabled = @IsEnabled
              WHEN NOT MATCHED THEN
                  INSERT (Name, ChainId, RpcUrl, ConfigJson, IsEnabled)
                  VALUES (@Name, @ChainId, @RpcUrl, @ConfigJson, @IsEnabled);");

        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@RpcUrl", rpcUrl);
        cmd.Parameters.AddWithValue("@ConfigJson", (object?)configJson ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@IsEnabled", isEnabled);

        await cmd.ExecuteNonQueryAsync();
    }
}
