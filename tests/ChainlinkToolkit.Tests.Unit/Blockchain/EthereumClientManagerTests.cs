using ChainlinkToolkit.Blockchain;
using ChainlinkToolkit.Core.Configuration;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ChainlinkToolkit.Tests.Unit.Blockchain;

public class EthereumClientManagerTests
{
    private static ToolkitSettings CreateSettings(params (string key, NetworkConfig config)[] networks)
    {
        var settings = new ToolkitSettings();
        foreach (var (key, config) in networks)
        {
            settings.Networks[key] = config;
        }
        return settings;
    }

    private static EthereumClientManager CreateManager(ToolkitSettings settings)
    {
        var options = Options.Create(settings);
        var logger = Mock.Of<ILogger<EthereumClientManager>>();
        var rateLimiter = new RpcRateLimiter(maxConcurrentPerEndpoint: 10, maxRequestsPerSecond: 100);
        var retryPolicy = new RpcRetryPolicy(maxRetries: 3, retryBaseDelayMs: 100, circuitBreakerThreshold: 5, circuitBreakerDurationMs: 30000);
        return new EthereumClientManager(options, logger, rateLimiter, retryPolicy);
    }

    [Fact]
    public void GetClient_ValidChainId_ReturnsWeb3Client()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        var client = manager.GetClient(11155111);

        client.Should().NotBeNull();
    }

    [Fact]
    public void GetClient_SameChainId_ReturnsSameInstance()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        var client1 = manager.GetClient(11155111);
        var client2 = manager.GetClient(11155111);

        client1.Should().BeSameAs(client2);
    }

    [Fact]
    public void GetClient_DifferentChainIds_ReturnDifferentInstances()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" }),
            ("amoy", new NetworkConfig { Name = "Polygon Amoy", ChainId = 80002, RpcUrl = "https://rpc-amoy.polygon.technology" })
        );
        var manager = CreateManager(settings);

        var client1 = manager.GetClient(11155111);
        var client2 = manager.GetClient(80002);

        client1.Should().NotBeSameAs(client2);
    }

    [Fact]
    public void GetClient_InvalidChainId_ThrowsInvalidOperationException()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        var act = () => manager.GetClient(999999);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*No network configuration found*999999*");
    }

    [Fact]
    public void GetNetworkConfigOrThrow_ValidChainId_ReturnsConfig()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        var config = manager.GetNetworkConfigOrThrow(11155111);

        config.Should().NotBeNull();
        config.Name.Should().Be("Sepolia");
        config.ChainId.Should().Be(11155111);
        config.RpcUrl.Should().Be("https://rpc.sepolia.org");
    }

    [Fact]
    public void GetNetworkConfigOrThrow_InvalidChainId_ThrowsWithAvailableChains()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" }),
            ("amoy", new NetworkConfig { Name = "Polygon Amoy", ChainId = 80002, RpcUrl = "https://rpc-amoy.polygon.technology" })
        );
        var manager = CreateManager(settings);

        var act = () => manager.GetNetworkConfigOrThrow(1);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*No network configuration found*chain ID 1*")
            .WithMessage("*Sepolia*")
            .WithMessage("*Polygon Amoy*");
    }

    [Fact]
    public void GetNetworkConfig_ValidChainId_ReturnsConfig()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        var config = manager.GetNetworkConfig(11155111);

        config.Should().NotBeNull();
        config!.Name.Should().Be("Sepolia");
    }

    [Fact]
    public void GetNetworkConfig_InvalidChainId_ReturnsNull()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        var config = manager.GetNetworkConfig(999999);

        config.Should().BeNull();
    }

    [Fact]
    public void GetNetworkConfigOrThrow_NoNetworksConfigured_ThrowsWithEmptyList()
    {
        var settings = CreateSettings(); // no networks
        var manager = CreateManager(settings);

        var act = () => manager.GetNetworkConfigOrThrow(1);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*No network configuration found*");
    }

    [Fact]
    public async Task AcquireNonceLockAsync_ReturnsDisposable()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        using var lockHandle = await manager.AcquireNonceLockAsync(11155111);

        lockHandle.Should().NotBeNull();
    }

    [Fact]
    public async Task AcquireNonceLockAsync_DifferentChains_AreIndependent()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" }),
            ("amoy", new NetworkConfig { Name = "Polygon Amoy", ChainId = 80002, RpcUrl = "https://rpc-amoy.polygon.technology" })
        );
        var manager = CreateManager(settings);

        // Acquiring nonce locks on different chains should not block each other
        using var lock1 = await manager.AcquireNonceLockAsync(11155111);
        using var lock2 = await manager.AcquireNonceLockAsync(80002);

        lock1.Should().NotBeNull();
        lock2.Should().NotBeNull();
    }

    [Fact]
    public async Task AcquireNonceLockAsync_SameChain_SerializesAccess()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        int concurrentCount = 0;
        int maxObservedConcurrent = 0;
        var lockObj = new object();

        var tasks = Enumerable.Range(0, 5).Select(async _ =>
        {
            using var nonceLock = await manager.AcquireNonceLockAsync(11155111);

            lock (lockObj)
            {
                concurrentCount++;
                if (concurrentCount > maxObservedConcurrent)
                    maxObservedConcurrent = concurrentCount;
            }

            await Task.Delay(10);

            lock (lockObj)
            {
                concurrentCount--;
            }
        }).ToArray();

        await Task.WhenAll(tasks);

        maxObservedConcurrent.Should().Be(1);
    }

    [Fact]
    public void GetClientWithAccount_ValidChainId_ReturnsAuthenticatedClient()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        // Use a well-known test private key (not real funds)
        var testPrivateKey = "0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80";
        var client = manager.GetClientWithAccount(11155111, testPrivateKey);

        client.Should().NotBeNull();
        client.TransactionManager.Account.Should().NotBeNull();
        client.TransactionManager.Account.Address.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void GetClientWithAccount_InvalidChainId_ThrowsInvalidOperationException()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        var testPrivateKey = "0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80";
        var act = () => manager.GetClientWithAccount(999999, testPrivateKey);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*No network configuration found*999999*");
    }

    [Fact]
    public void GetClientWithAccount_MultipleCalls_ReturnDifferentInstances()
    {
        var settings = CreateSettings(
            ("sepolia", new NetworkConfig { Name = "Sepolia", ChainId = 11155111, RpcUrl = "https://rpc.sepolia.org" })
        );
        var manager = CreateManager(settings);

        var testPrivateKey = "0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80";
        var client1 = manager.GetClientWithAccount(11155111, testPrivateKey);
        var client2 = manager.GetClientWithAccount(11155111, testPrivateKey);

        // GetClientWithAccount always creates new instances (not cached)
        client1.Should().NotBeSameAs(client2);
    }
}
