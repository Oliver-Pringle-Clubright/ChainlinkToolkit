using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class SavedContractRepository
{
    private readonly SqlConnectionFactory _factory;

    public SavedContractRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<int> InsertAsync(string name, string address, int chainId, string abi)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"INSERT INTO SavedContracts (Name, Address, ChainId, Abi, CreatedAt)
              OUTPUT INSERTED.Id
              VALUES (@Name, @Address, @ChainId, @Abi, SYSUTCDATETIME())");

        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@Address", address);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@Abi", abi);

        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task DeleteAsync(int id)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn, "DELETE FROM SavedContracts WHERE Id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<SavedContract>> GetAllAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Id, Name, Address, ChainId, Abi, CreatedAt FROM SavedContracts ORDER BY Name");

        using var reader = await cmd.ExecuteReaderAsync();
        var contracts = new List<SavedContract>();

        while (await reader.ReadAsync())
        {
            contracts.Add(new SavedContract(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.GetString(4),
                reader.GetDateTime(5)));
        }

        return contracts;
    }

    public async Task<List<SavedContract>> GetByChainIdAsync(int chainId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Id, Name, Address, ChainId, Abi, CreatedAt FROM SavedContracts WHERE ChainId = @ChainId ORDER BY Name");
        cmd.Parameters.AddWithValue("@ChainId", chainId);

        using var reader = await cmd.ExecuteReaderAsync();
        var contracts = new List<SavedContract>();

        while (await reader.ReadAsync())
        {
            contracts.Add(new SavedContract(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.GetString(4),
                reader.GetDateTime(5)));
        }

        return contracts;
    }
}
