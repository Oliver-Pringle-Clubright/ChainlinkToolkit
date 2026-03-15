using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class WalletRepository
{
    private readonly SqlConnectionFactory _factory;

    public WalletRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<int> InsertAsync(string name, string address, string? encryptedKey)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"INSERT INTO Wallets (Name, Address, EncryptedPrivateKey, IsActive, CreatedAt)
              VALUES (@Name, @Address, @EncryptedPrivateKey, 0, SYSUTCDATETIME());
              SELECT CAST(SCOPE_IDENTITY() AS INT);");

        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@Address", address);
        cmd.Parameters.AddWithValue("@EncryptedPrivateKey", (object?)encryptedKey ?? DBNull.Value);

        var result = await cmd.ExecuteScalarAsync();
        return (int)result!;
    }

    public async Task<List<WalletInfo>> GetAllAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Id, Name, Address, IsActive, CreatedAt FROM Wallets ORDER BY Id");

        using var reader = await cmd.ExecuteReaderAsync();
        var wallets = new List<WalletInfo>();

        while (await reader.ReadAsync())
        {
            wallets.Add(new WalletInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetBoolean(3),
                reader.GetDateTime(4)));
        }

        return wallets;
    }

    public async Task<WalletInfo?> GetByIdAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Id, Name, Address, IsActive, CreatedAt FROM Wallets WHERE Id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);

        using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new WalletInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetBoolean(3),
                reader.GetDateTime(4));
        }

        return null;
    }

    public async Task<WalletInfo?> GetActiveAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Id, Name, Address, IsActive, CreatedAt FROM Wallets WHERE IsActive = 1");

        using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new WalletInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetBoolean(3),
                reader.GetDateTime(4));
        }

        return null;
    }

    public async Task SetActiveAsync(int id)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"UPDATE Wallets SET IsActive = 0;
              UPDATE Wallets SET IsActive = 1 WHERE Id = @Id;");
        cmd.Parameters.AddWithValue("@Id", id);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<string?> GetEncryptedKeyAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT EncryptedPrivateKey FROM Wallets WHERE Id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);

        var result = await cmd.ExecuteScalarAsync();
        return result == DBNull.Value ? null : result as string;
    }

    public async Task DeleteAsync(int id)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn, "DELETE FROM Wallets WHERE Id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);

        await cmd.ExecuteNonQueryAsync();
    }
}
