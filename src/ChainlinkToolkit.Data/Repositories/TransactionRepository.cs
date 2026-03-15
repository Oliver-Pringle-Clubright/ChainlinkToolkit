using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class TransactionRepository
{
    private readonly SqlConnectionFactory _factory;

    public TransactionRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task InsertAsync(
        string txHash, string from, string to, decimal value,
        string? method, long gasUsed, bool success, int chainId, DateTime timestamp)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"INSERT INTO Transactions (TransactionHash, FromAddress, ToAddress, Value, Method, GasUsed, Success, ChainId, Timestamp)
              VALUES (@TxHash, @From, @To, @Value, @Method, @GasUsed, @Success, @ChainId, @Timestamp)");

        cmd.Parameters.AddWithValue("@TxHash", txHash);
        cmd.Parameters.AddWithValue("@From", from);
        cmd.Parameters.AddWithValue("@To", to);
        cmd.Parameters.AddWithValue("@Value", value);
        cmd.Parameters.AddWithValue("@Method", (object?)method ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@GasUsed", gasUsed);
        cmd.Parameters.AddWithValue("@Success", success);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@Timestamp", timestamp);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<TransactionInfo?> GetByHashAsync(string txHash)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT Id, TransactionHash, FromAddress, ToAddress, Value, Method, GasUsed, Success, ChainId, Timestamp
              FROM Transactions WHERE TransactionHash = @TxHash");
        cmd.Parameters.AddWithValue("@TxHash", txHash);

        using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new TransactionInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetInt64(6),
                reader.GetBoolean(7),
                reader.GetInt32(8),
                reader.GetDateTime(9));
        }

        return null;
    }

    public async Task<List<TransactionInfo>> GetRecentAsync(int chainId, int limit = 50)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT TOP(@Limit) Id, TransactionHash, FromAddress, ToAddress, Value, Method, GasUsed, Success, ChainId, Timestamp
              FROM Transactions WHERE ChainId = @ChainId
              ORDER BY Timestamp DESC");
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@Limit", limit);

        using var reader = await cmd.ExecuteReaderAsync();
        var transactions = new List<TransactionInfo>();

        while (await reader.ReadAsync())
        {
            transactions.Add(new TransactionInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetInt64(6),
                reader.GetBoolean(7),
                reader.GetInt32(8),
                reader.GetDateTime(9)));
        }

        return transactions;
    }

    public async Task<List<TransactionInfo>> GetRecentAcrossAllChainsAsync(int limit = 20)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT TOP(@Limit) Id, TransactionHash, FromAddress, ToAddress, Value, Method, GasUsed, Success, ChainId, Timestamp
              FROM Transactions
              ORDER BY Timestamp DESC");
        cmd.Parameters.AddWithValue("@Limit", limit);

        using var reader = await cmd.ExecuteReaderAsync();
        var transactions = new List<TransactionInfo>();

        while (await reader.ReadAsync())
        {
            transactions.Add(new TransactionInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetInt64(6),
                reader.GetBoolean(7),
                reader.GetInt32(8),
                reader.GetDateTime(9)));
        }

        return transactions;
    }

    public async Task<int> GetCountSinceAsync(DateTime since)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT COUNT(*) FROM Transactions WHERE Timestamp >= @Since");
        cmd.Parameters.AddWithValue("@Since", since);

        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<List<TransactionInfo>> GetByContractAsync(string contractAddress, int chainId, int limit = 50)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT TOP(@Limit) Id, TransactionHash, FromAddress, ToAddress, Value, Method, GasUsed, Success, ChainId, Timestamp
              FROM Transactions WHERE ToAddress = @Address AND ChainId = @ChainId
              ORDER BY Timestamp DESC");
        cmd.Parameters.AddWithValue("@Address", contractAddress);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@Limit", limit);

        using var reader = await cmd.ExecuteReaderAsync();
        var transactions = new List<TransactionInfo>();

        while (await reader.ReadAsync())
        {
            transactions.Add(new TransactionInfo(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDecimal(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetInt64(6),
                reader.GetBoolean(7),
                reader.GetInt32(8),
                reader.GetDateTime(9)));
        }

        return transactions;
    }
}
