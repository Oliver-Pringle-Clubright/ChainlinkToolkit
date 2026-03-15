using ChainlinkToolkit.Core.Configuration;
using Microsoft.Data.SqlClient;

namespace ChainlinkToolkit.Data;

public class SqlConnectionFactory
{
    private readonly string _connectionString;
    private readonly int _commandTimeoutSeconds;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public string ConnectionString => _connectionString;

    public int DefaultCommandTimeout => _commandTimeoutSeconds;

    public SqlConnectionFactory(ToolkitSettings settings)
    {
        _connectionString = ApplyConnectTimeout(settings.SqlConnectionString, settings.SqlConnectTimeoutSeconds);
        _commandTimeoutSeconds = settings.SqlCommandTimeoutSeconds;
    }

    public SqlConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }

    public SqlCommand CreateCommand(SqlConnection conn, string sql)
    {
        var cmd = new SqlCommand(sql, conn);
        cmd.CommandTimeout = _commandTimeoutSeconds;
        return cmd;
    }

    public async Task<IDisposable> AcquireWriteLockAsync(CancellationToken cancellationToken = default)
    {
        await _writeLock.WaitAsync(cancellationToken);
        return new WriteLockReleaser(_writeLock);
    }

    private static string ApplyConnectTimeout(string connectionString, int connectTimeoutSeconds)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        // Only override if the connection string does not already specify a connect timeout
        // SqlConnectionStringBuilder defaults ConnectTimeout to 15, so we check whether the
        // original string explicitly contains a timeout keyword before deciding to leave it alone.
        var lower = connectionString.ToLowerInvariant();
        if (!lower.Contains("connect timeout") && !lower.Contains("connection timeout"))
        {
            builder.ConnectTimeout = connectTimeoutSeconds;
        }
        return builder.ConnectionString;
    }

    private sealed class WriteLockReleaser : IDisposable
    {
        private readonly SemaphoreSlim _semaphore;
        private bool _disposed;

        public WriteLockReleaser(SemaphoreSlim semaphore)
        {
            _semaphore = semaphore;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                _semaphore.Release();
            }
        }
    }
}
