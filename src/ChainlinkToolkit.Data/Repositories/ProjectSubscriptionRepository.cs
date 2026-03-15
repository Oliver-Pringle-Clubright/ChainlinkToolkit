using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class ProjectSubscriptionRepository
{
    private readonly SqlConnectionFactory _factory;

    public ProjectSubscriptionRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<int> InsertAsync(int projectId, int chainId, string name, int? subscriptionId)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"INSERT INTO Projects_ChainLinkSubscriptions (ProjectId, ChainId, Name, SubscriptionId)
              OUTPUT INSERTED.Id
              VALUES (@ProjectId, @ChainId, @Name, @SubscriptionId)");

        cmd.Parameters.AddWithValue("@ProjectId", projectId);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@SubscriptionId", (object?)subscriptionId ?? DBNull.Value);

        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateAsync(int id, int chainId, string name, int? subscriptionId)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"UPDATE Projects_ChainLinkSubscriptions
              SET ChainId = @ChainId, Name = @Name, SubscriptionId = @SubscriptionId
              WHERE Id = @Id");

        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@ChainId", chainId);
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@SubscriptionId", (object?)subscriptionId ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int id)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn, "DELETE FROM Projects_ChainLinkSubscriptions WHERE Id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<ProjectFunctionsSubscriptionLink>> GetByProjectIdAsync(int projectId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT Id, ProjectId, ChainId, Name, SubscriptionId
              FROM Projects_ChainLinkSubscriptions
              WHERE ProjectId = @ProjectId
              ORDER BY Name");

        cmd.Parameters.AddWithValue("@ProjectId", projectId);

        using var reader = await cmd.ExecuteReaderAsync();
        var links = new List<ProjectFunctionsSubscriptionLink>();

        while (await reader.ReadAsync())
        {
            links.Add(new ProjectFunctionsSubscriptionLink(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4)));
        }

        return links;
    }
}
