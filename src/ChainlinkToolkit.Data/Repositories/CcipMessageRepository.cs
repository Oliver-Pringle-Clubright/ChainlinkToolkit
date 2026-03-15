using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class CcipMessageRepository
{
    private readonly SqlConnectionFactory _factory;

    public CcipMessageRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task InsertAsync(
        string messageId, int sourceChainId, int destChainId,
        string status, string? txHash, DateTime sentAt)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"INSERT INTO CcipMessages (MessageId, SourceChainId, DestChainId, Status, TransactionHash, SentAt)
              VALUES (@MessageId, @SourceChainId, @DestChainId, @Status, @TxHash, @SentAt)");

        cmd.Parameters.AddWithValue("@MessageId", messageId);
        cmd.Parameters.AddWithValue("@SourceChainId", sourceChainId);
        cmd.Parameters.AddWithValue("@DestChainId", destChainId);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@TxHash", (object?)txHash ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@SentAt", sentAt);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateStatusAsync(string messageId, string status, DateTime? completedAt)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"UPDATE CcipMessages SET Status = @Status, CompletedAt = @CompletedAt
              WHERE MessageId = @MessageId");

        cmd.Parameters.AddWithValue("@MessageId", messageId);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@CompletedAt", (object?)completedAt ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<CcipMessageStatus?> GetByMessageIdAsync(string messageId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT MessageId, SourceChainId, DestChainId, Status, TransactionHash, SentAt, CompletedAt
              FROM CcipMessages WHERE MessageId = @MessageId");
        cmd.Parameters.AddWithValue("@MessageId", messageId);

        using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new CcipMessageStatus(
                reader.GetString(0),
                reader.GetInt32(1).ToString(),
                reader.GetInt32(2).ToString(),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetDateTime(5),
                reader.IsDBNull(6) ? null : reader.GetDateTime(6));
        }

        return null;
    }

    public async Task<List<CcipMessageStatus>> GetRecentAsync(int limit = 50)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT TOP(@Limit) MessageId, SourceChainId, DestChainId, Status, TransactionHash, SentAt, CompletedAt
              FROM CcipMessages ORDER BY SentAt DESC");
        cmd.Parameters.AddWithValue("@Limit", limit);

        using var reader = await cmd.ExecuteReaderAsync();
        var messages = new List<CcipMessageStatus>();

        while (await reader.ReadAsync())
        {
            messages.Add(new CcipMessageStatus(
                reader.GetString(0),
                reader.GetInt32(1).ToString(),
                reader.GetInt32(2).ToString(),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetDateTime(5),
                reader.IsDBNull(6) ? null : reader.GetDateTime(6)));
        }

        return messages;
    }
}
