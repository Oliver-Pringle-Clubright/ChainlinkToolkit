using ChainlinkToolkit.Core.Models;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data.Repositories;

public class FunctionsTemplateRepository
{
    private readonly SqlConnectionFactory _factory;

    public FunctionsTemplateRepository(SqlConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<int> InsertAsync(string name, string? description, string sourceCode, string? defaultArgs, string language = "JavaScript")
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"INSERT INTO FunctionsTemplates (Name, Description, SourceCode, DefaultArgs, Language, CreatedAt, UpdatedAt)
              OUTPUT INSERTED.Id
              VALUES (@Name, @Description, @SourceCode, @DefaultArgs, @Language, SYSUTCDATETIME(), SYSUTCDATETIME())");

        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@SourceCode", sourceCode);
        cmd.Parameters.AddWithValue("@DefaultArgs", (object?)defaultArgs ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Language", language);

        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateAsync(int id, string name, string? description, string sourceCode, string? defaultArgs, string language = "JavaScript")
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            @"UPDATE FunctionsTemplates
              SET Name = @Name, Description = @Description, SourceCode = @SourceCode,
                  DefaultArgs = @DefaultArgs, Language = @Language, UpdatedAt = SYSUTCDATETIME()
              WHERE Id = @Id");

        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Name", name);
        cmd.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@SourceCode", sourceCode);
        cmd.Parameters.AddWithValue("@DefaultArgs", (object?)defaultArgs ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Language", language);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int id)
    {
        using var writeLock = await _factory.AcquireWriteLockAsync();
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn, "DELETE FROM FunctionsTemplates WHERE Id = @Id");
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<FunctionsTemplate>> GetAllAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn,
            "SELECT Id, Name, Description, SourceCode, DefaultArgs, Language, CreatedAt, UpdatedAt FROM FunctionsTemplates ORDER BY Name");

        using var reader = await cmd.ExecuteReaderAsync();
        var templates = new List<FunctionsTemplate>();

        while (await reader.ReadAsync())
        {
            templates.Add(new FunctionsTemplate(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetString(5),
                reader.GetDateTime(6),
                reader.GetDateTime(7)));
        }

        return templates;
    }

    public async Task<int> GetCountAsync()
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = _factory.CreateCommand(conn, "SELECT COUNT(*) FROM FunctionsTemplates");
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task SeedDefaultTemplatesAsync()
    {
        if (await GetCountAsync() > 0) return;

        await InsertAsync(
            "HTTP GET Request",
            "Fetches JSON data from any URL via GET request",
            @"const url = args[0];
const response = await Functions.makeHttpRequest({
  url: url,
  method: ""GET""
});
if (response.error) throw Error(""Request failed"");
return Functions.encodeString(JSON.stringify(response.data));",
            "[\"https://api.coingecko.com/api/v3/ping\"]");

        await InsertAsync(
            "Multi-Source Price",
            "Fetches price from multiple sources and returns the average",
            @"const symbol = args[0];
const [cgRes, ccRes] = await Promise.all([
  Functions.makeHttpRequest({
    url: `https://api.coingecko.com/api/v3/simple/price?ids=${symbol}&vs_currencies=usd`
  }),
  Functions.makeHttpRequest({
    url: `https://api.coincap.io/v2/assets/${symbol}`
  })
]);
const prices = [];
if (!cgRes.error && cgRes.data[symbol]) prices.push(cgRes.data[symbol].usd);
if (!ccRes.error && ccRes.data?.data) prices.push(parseFloat(ccRes.data.data.priceUsd));
const valid = prices.filter(p => p > 0);
if (valid.length === 0) throw Error(""No valid prices"");
const avg = valid.reduce((a, b) => a + b, 0) / valid.length;
return Functions.encodeUint256(Math.round(avg * 1e8));",
            "[\"ethereum\"]");

        await InsertAsync(
            "POST Request with Auth",
            "Sends a POST request with JSON body and authorization header",
            @"const apiUrl = args[0];
const payload = args[1];
const response = await Functions.makeHttpRequest({
  url: apiUrl,
  method: ""POST"",
  headers: { ""Content-Type"": ""application/json"" },
  data: JSON.parse(payload)
});
if (response.error) throw Error(`API error: ${response.code}`);
return Functions.encodeString(JSON.stringify(response.data));",
            "[\"https://httpbin.org/post\", \"{\\\"key\\\":\\\"value\\\"}\"]");

        await InsertAsync(
            "Weather Oracle",
            "Fetches current weather data for a city and returns temperature",
            @"const city = args[0];
const url = `https://wttr.in/${encodeURIComponent(city)}?format=j1`;
const response = await Functions.makeHttpRequest({ url });
if (response.error) throw Error(""Weather API failed"");
const tempC = response.data.current_condition[0].temp_C;
const humidity = response.data.current_condition[0].humidity;
return Functions.encodeString(
  JSON.stringify({ tempC: parseInt(tempC), humidity: parseInt(humidity) })
);",
            "[\"London\"]");
    }
}
