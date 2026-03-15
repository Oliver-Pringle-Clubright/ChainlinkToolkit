using ChainlinkToolkit.Core.Configuration;
using ChainlinkToolkit.Data;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Xunit;

namespace ChainlinkToolkit.Tests.Unit.Services;

public class SqlConnectionFactoryTests
{
    private static ToolkitSettings CreateSettings(
        string connectionString = "Server=(localdb)\\MSSQLLocalDB;Database=TestDb;Trusted_Connection=True;TrustServerCertificate=True;",
        int commandTimeoutSeconds = 30,
        int connectTimeoutSeconds = 15)
    {
        return new ToolkitSettings
        {
            SqlConnectionString = connectionString,
            SqlCommandTimeoutSeconds = commandTimeoutSeconds,
            SqlConnectTimeoutSeconds = connectTimeoutSeconds
        };
    }

    [Fact]
    public void Constructor_DefaultTimeouts_AppliesConnectTimeout()
    {
        var settings = CreateSettings();
        var factory = new SqlConnectionFactory(settings);

        factory.DefaultCommandTimeout.Should().Be(30);
        // The connection string should contain the connect timeout
        factory.ConnectionString.Should().Contain("Connect Timeout=15");
    }

    [Fact]
    public void Constructor_CustomTimeouts_AppliesValues()
    {
        var settings = CreateSettings(commandTimeoutSeconds: 60, connectTimeoutSeconds: 45);
        var factory = new SqlConnectionFactory(settings);

        factory.DefaultCommandTimeout.Should().Be(60);
        factory.ConnectionString.Should().Contain("Connect Timeout=45");
    }

    [Fact]
    public void Constructor_ConnectionStringWithExistingTimeout_DoesNotOverride()
    {
        var connStr = "Server=myserver;Database=TestDb;Connect Timeout=120;Trusted_Connection=True;TrustServerCertificate=True;";
        var settings = CreateSettings(connectionString: connStr, connectTimeoutSeconds: 15);
        var factory = new SqlConnectionFactory(settings);

        // Should preserve the original 120, not override with 15
        factory.ConnectionString.Should().Contain("Connect Timeout=120");
        factory.ConnectionString.Should().NotContain("Connect Timeout=15");
    }

    [Fact]
    public void Constructor_ConnectionStringWithConnectionTimeout_DoesNotOverride()
    {
        var connStr = "Server=myserver;Database=TestDb;Connection Timeout=90;Trusted_Connection=True;TrustServerCertificate=True;";
        var settings = CreateSettings(connectionString: connStr, connectTimeoutSeconds: 15);
        var factory = new SqlConnectionFactory(settings);

        // "Connection Timeout" is an alias for "Connect Timeout" -- should not be overridden
        // SqlConnectionStringBuilder normalizes to "Connect Timeout"
        factory.ConnectionString.Should().Contain("Connect Timeout=90");
    }

    [Fact]
    public void CreateConnection_ReturnsNewSqlConnection()
    {
        var settings = CreateSettings();
        var factory = new SqlConnectionFactory(settings);

        using var conn = factory.CreateConnection();

        conn.Should().NotBeNull();
        conn.Should().BeOfType<SqlConnection>();
        conn.ConnectionString.Should().Be(factory.ConnectionString);
    }

    [Fact]
    public void CreateConnection_MultipleCalls_ReturnDifferentInstances()
    {
        var settings = CreateSettings();
        var factory = new SqlConnectionFactory(settings);

        using var conn1 = factory.CreateConnection();
        using var conn2 = factory.CreateConnection();

        conn1.Should().NotBeSameAs(conn2);
    }

    [Fact]
    public void CreateCommand_SetsTimeoutOnCommand()
    {
        var settings = CreateSettings(commandTimeoutSeconds: 45);
        var factory = new SqlConnectionFactory(settings);

        using var conn = factory.CreateConnection();
        using var cmd = factory.CreateCommand(conn, "SELECT 1");

        cmd.CommandTimeout.Should().Be(45);
        cmd.CommandText.Should().Be("SELECT 1");
        cmd.Connection.Should().BeSameAs(conn);
    }

    [Fact]
    public void CreateCommand_DefaultTimeout_Uses30Seconds()
    {
        var settings = CreateSettings(commandTimeoutSeconds: 30);
        var factory = new SqlConnectionFactory(settings);

        using var conn = factory.CreateConnection();
        using var cmd = factory.CreateCommand(conn, "SELECT * FROM Table1");

        cmd.CommandTimeout.Should().Be(30);
    }

    [Fact]
    public void CreateCommand_CustomTimeout_UsesSettingsValue()
    {
        var settings = CreateSettings(commandTimeoutSeconds: 120);
        var factory = new SqlConnectionFactory(settings);

        using var conn = factory.CreateConnection();
        using var cmd = factory.CreateCommand(conn, "EXEC LongRunningProc");

        cmd.CommandTimeout.Should().Be(120);
    }

    [Fact]
    public async Task AcquireWriteLockAsync_ReturnsDisposable()
    {
        var settings = CreateSettings();
        var factory = new SqlConnectionFactory(settings);

        using var lockHandle = await factory.AcquireWriteLockAsync();

        lockHandle.Should().NotBeNull();
    }

    [Fact]
    public async Task AcquireWriteLockAsync_SerializesAccess()
    {
        var settings = CreateSettings();
        var factory = new SqlConnectionFactory(settings);

        int concurrentCount = 0;
        int maxObservedConcurrent = 0;
        var lockObj = new object();

        var tasks = Enumerable.Range(0, 5).Select(async _ =>
        {
            using var writeLock = await factory.AcquireWriteLockAsync();

            lock (lockObj)
            {
                concurrentCount++;
                if (concurrentCount > maxObservedConcurrent)
                    maxObservedConcurrent = concurrentCount;
            }

            await Task.Delay(20); // Simulate work

            lock (lockObj)
            {
                concurrentCount--;
            }
        }).ToArray();

        await Task.WhenAll(tasks);

        // Write lock should serialize access: at most 1 concurrent
        maxObservedConcurrent.Should().Be(1);
    }

    [Fact]
    public async Task AcquireWriteLockAsync_WithCancellation_ThrowsOperationCanceled()
    {
        var settings = CreateSettings();
        var factory = new SqlConnectionFactory(settings);

        // Acquire the write lock
        var firstLock = await factory.AcquireWriteLockAsync();

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        // Second acquire should fail due to cancellation
        var act = async () => await factory.AcquireWriteLockAsync(cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();

        firstLock.Dispose();
    }

    [Fact]
    public void DefaultCommandTimeout_MatchesSettingsValue()
    {
        var settings = CreateSettings(commandTimeoutSeconds: 77);
        var factory = new SqlConnectionFactory(settings);

        factory.DefaultCommandTimeout.Should().Be(77);
    }
}
