using ChainlinkToolkit.Blockchain;
using FluentAssertions;
using Xunit;

namespace ChainlinkToolkit.Tests.Unit.Services;

public class RpcRateLimiterTests
{
    [Fact]
    public async Task AcquireAsync_SingleRequest_Succeeds()
    {
        var limiter = new RpcRateLimiter(maxConcurrentPerEndpoint: 5, maxRequestsPerSecond: 100);

        var permit = await limiter.AcquireAsync("https://rpc.test.org");

        permit.Should().NotBeNull();
        permit.Dispose();
    }

    [Fact]
    public async Task AcquireAsync_ReleasesPermitOnDispose()
    {
        // With concurrency limit of 1, acquiring twice without releasing should block
        var limiter = new RpcRateLimiter(maxConcurrentPerEndpoint: 1, maxRequestsPerSecond: 100);

        var permit1 = await limiter.AcquireAsync("https://rpc.test.org");
        permit1.Dispose();

        // After disposing, we should be able to acquire again immediately
        var permit2 = await limiter.AcquireAsync("https://rpc.test.org");
        permit2.Should().NotBeNull();
        permit2.Dispose();
    }

    [Fact]
    public async Task AcquireAsync_ConcurrentRequests_AreLimited()
    {
        const int maxConcurrent = 3;
        var limiter = new RpcRateLimiter(maxConcurrentPerEndpoint: maxConcurrent, maxRequestsPerSecond: 1000);
        var concurrentCount = 0;
        var maxObservedConcurrent = 0;
        var lockObj = new object();

        var tasks = Enumerable.Range(0, 10).Select(async _ =>
        {
            using var permit = await limiter.AcquireAsync("https://rpc.test.org");

            lock (lockObj)
            {
                concurrentCount++;
                if (concurrentCount > maxObservedConcurrent)
                    maxObservedConcurrent = concurrentCount;
            }

            // Simulate some work
            await Task.Delay(50);

            lock (lockObj)
            {
                concurrentCount--;
            }
        }).ToArray();

        await Task.WhenAll(tasks);

        maxObservedConcurrent.Should().BeLessThanOrEqualTo(maxConcurrent);
    }

    [Fact]
    public async Task AcquireAsync_DifferentEndpoints_AreIndependent()
    {
        var limiter = new RpcRateLimiter(maxConcurrentPerEndpoint: 1, maxRequestsPerSecond: 1000);

        // Acquire from two different endpoints — both should succeed without blocking
        var permit1 = await limiter.AcquireAsync("https://rpc1.test.org");
        var permit2 = await limiter.AcquireAsync("https://rpc2.test.org");

        permit1.Should().NotBeNull();
        permit2.Should().NotBeNull();

        permit1.Dispose();
        permit2.Dispose();
    }

    [Fact]
    public async Task AcquireAsync_WithCancellation_ThrowsOperationCanceledException()
    {
        var limiter = new RpcRateLimiter(maxConcurrentPerEndpoint: 1, maxRequestsPerSecond: 1000);

        // Acquire the only slot
        var permit = await limiter.AcquireAsync("https://rpc.test.org");

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        // Second acquire should eventually be cancelled
        var act = async () => await limiter.AcquireAsync("https://rpc.test.org", cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();

        permit.Dispose();
    }

    [Fact]
    public async Task AcquireAsync_DoubleDispose_DoesNotThrow()
    {
        var limiter = new RpcRateLimiter(maxConcurrentPerEndpoint: 1, maxRequestsPerSecond: 1000);

        var permit = await limiter.AcquireAsync("https://rpc.test.org");

        // Double dispose should be safe
        permit.Dispose();
        var act = () => permit.Dispose();
        act.Should().NotThrow();
    }
}
