using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class ProjectRepository
{
    private readonly SqlConnectionFactory _factory;

    public ProjectRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task UpsertAsync(string name, string path, string projectType, string? chainlinkServices)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"MERGE Projects AS target
              USING (SELECT @Path AS Path) AS source
              ON target.Path = source.Path
              WHEN MATCHED THEN
                  UPDATE SET Name = @Name, ProjectType = @ProjectType,
                             ChainlinkServices = @ChainlinkServices, LastScanned = SYSUTCDATETIME()
              WHEN NOT MATCHED THEN
                  INSERT (Name, Path, ProjectType, ChainlinkServices, LastScanned)
                  VALUES (@Name, @Path, @ProjectType, @ChainlinkServices, SYSUTCDATETIME());");

        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@Path", path);
        cmd.Parameters.AddWithValue("@ProjectType", projectType);
        cmd.Parameters.AddWithValue("@ChainlinkServices", (object?)chainlinkServices ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<ScannedProject>> GetAllAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Name, Path, ProjectType, ChainlinkServices, LastScanned FROM Projects ORDER BY Name");

        using var reader = await cmd.ExecuteReaderAsync();
        var projects = new List<ScannedProject>();

        while (await reader.ReadAsync())
        {
            var services = reader.IsDBNull(3) ? null : reader.GetString(3);
            projects.Add(new ScannedProject(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                ParseServicesList(services),
                reader.GetDateTime(4)));
        }

        return projects;
    }

    public async Task<List<ScannedProjectWithId>> GetAllWithIdAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Id, Name, Path, ProjectType, ChainlinkServices, LastScanned, WalletId FROM Projects ORDER BY Name");

        using var reader = await cmd.ExecuteReaderAsync();
        var projects = new List<ScannedProjectWithId>();

        while (await reader.ReadAsync())
        {
            var services = reader.IsDBNull(4) ? null : reader.GetString(4);
            projects.Add(new ScannedProjectWithId(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                ParseServicesList(services),
                reader.GetDateTime(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6)));
        }

        return projects;
    }

    public async Task SetWalletAsync(int projectId, int? walletId)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "UPDATE Projects SET WalletId = @WalletId WHERE Id = @Id");
        cmd.Parameters.AddWithValue("@Id", projectId);
        cmd.Parameters.AddWithValue("@WalletId", (object?)walletId ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<ScannedProject>> GetChainlinkProjectsAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"SELECT Name, Path, ProjectType, ChainlinkServices, LastScanned
              FROM Projects
              WHERE ChainlinkServices IS NOT NULL AND ChainlinkServices <> ''
              ORDER BY Name");

        using var reader = await cmd.ExecuteReaderAsync();
        var projects = new List<ScannedProject>();

        while (await reader.ReadAsync())
        {
            var services = reader.GetString(3);
            projects.Add(new ScannedProject(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                ParseServicesList(services),
                reader.GetDateTime(4)));
        }

        return projects;
    }

    private static List<string> ParseServicesList(string? services)
    {
        if (string.IsNullOrWhiteSpace(services))
            return new List<string>();

        return services.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                       .ToList();
    }
}
