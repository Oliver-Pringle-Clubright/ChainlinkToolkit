using ChainlinkToolkit.Blockchain;
using FluentAssertions;
using Xunit;

namespace ChainlinkToolkit.Tests.Unit.Services;

public class RpcRetryPolicyTests
{
    [Fact]
    public async Task ExecuteAsync_SucceedsFirstAttempt_ReturnsResult()
    {
        var policy = new RpcRetryPolicy(3, 100, 5, 30000);
        var result = await policy.ExecuteAsync("https://rpc.test", () => Task.FromResult(42));
        result.Should().Be(42);
    }

    [Fact]
    public async Task ExecuteAsync_TransientFailureThenSuccess_Retries()
    {
        var policy = new RpcRetryPolicy(3, 50, 5, 30000);
        int attempts = 0;
        var result = await policy.ExecuteAsync("https://rpc.test", () =>
        {
            attempts++;
            if (attempts < 3) throw new HttpRequestException("connection reset");
            return Task.FromResult("ok");
        });
        result.Should().Be("ok");
        attempts.Should().Be(3);
    }

    [Fact]
    public async Task ExecuteAsync_NonTransientFailure_DoesNotRetry()
    {
        var policy = new RpcRetryPolicy(3, 50, 5, 30000);
        int attempts = 0;
        var act = async () => await policy.ExecuteAsync("https://rpc.test", () =>
        {
            attempts++;
            throw new ArgumentException("bad argument");
#pragma warning disable CS0162 // Unreachable code detected
            return Task.FromResult(0);
#pragma warning restore CS0162
        });
        await act.Should().ThrowAsync<ArgumentException>();
        attempts.Should().Be(1);
    }

    [Fact]
    public async Task ExecuteAsync_ExceedsMaxRetries_ThrowsLast()
    {
        var policy = new RpcRetryPolicy(2, 10, 5, 30000);
        int attempts = 0;
        var act = async () => await policy.ExecuteAsync("https://rpc.test", () =>
        {
            attempts++;
            throw new HttpRequestException("timeout");
#pragma warning disable CS0162 // Unreachable code detected
            return Task.FromResult(0);
#pragma warning restore CS0162
        });
        await act.Should().ThrowAsync<HttpRequestException>();
        attempts.Should().Be(3); // initial + 2 retries
    }

    [Fact]
    public async Task ExecuteAsync_CircuitBreaker_OpensAfterThreshold()
    {
        var policy = new RpcRetryPolicy(0, 10, 3, 60000); // 0 retries, threshold = 3
        // Trigger 3 failures to open circuit
        for (int i = 0; i < 3; i++)
        {
            try
            {
                await policy.ExecuteAsync("https://rpc.test", () =>
                {
                    throw new HttpRequestException("fail");
#pragma warning disable CS0162
                    return Task.FromResult(0);
#pragma warning restore CS0162
                });
            }
            catch (HttpRequestException) { }
        }
        // Next call should fail with circuit open
        var act = async () => await policy.ExecuteAsync("https://rpc.test", () => Task.FromResult(0));
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Circuit breaker*");
    }

    [Fact]
    public async Task ExecuteAsync_VoidOverload_Works()
    {
        var policy = new RpcRetryPolicy(3, 50, 5, 30000);
        bool called = false;
        await policy.ExecuteAsync("https://rpc.test", () => { called = true; return Task.CompletedTask; });
        called.Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteAsync_DifferentEndpoints_IndependentCircuits()
    {
        var policy = new RpcRetryPolicy(0, 10, 2, 60000);
        // Open circuit on endpoint A
        for (int i = 0; i < 2; i++)
        {
            try
            {
                await policy.ExecuteAsync("https://rpc-a.test", () =>
                {
                    throw new HttpRequestException("fail");
#pragma warning disable CS0162
                    return Task.FromResult(0);
#pragma warning restore CS0162
                });
            }
            catch (HttpRequestException) { }
        }
        // Endpoint B should still work
        var result = await policy.ExecuteAsync("https://rpc-b.test", () => Task.FromResult(99));
        result.Should().Be(99);
    }

    [Fact]
    public async Task ExecuteAsync_TaskCanceledException_IsTransient()
    {
        var policy = new RpcRetryPolicy(1, 10, 5, 30000);
        int attempts = 0;
        var result = await policy.ExecuteAsync("https://rpc.test", () =>
        {
            attempts++;
            if (attempts == 1) throw new TaskCanceledException("request timed out");
            return Task.FromResult("recovered");
        });
        result.Should().Be("recovered");
        attempts.Should().Be(2);
    }

    [Fact]
    public async Task ExecuteAsync_TimeoutException_IsTransient()
    {
        var policy = new RpcRetryPolicy(1, 10, 5, 30000);
        int attempts = 0;
        var result = await policy.ExecuteAsync("https://rpc.test", () =>
        {
            attempts++;
            if (attempts == 1) throw new TimeoutException("timed out");
            return Task.FromResult("recovered");
        });
        result.Should().Be("recovered");
        attempts.Should().Be(2);
    }

    [Fact]
    public async Task ExecuteAsync_VoidOverload_RetriesOnTransient()
    {
        var policy = new RpcRetryPolicy(2, 10, 5, 30000);
        int attempts = 0;
        await policy.ExecuteAsync("https://rpc.test", () =>
        {
            attempts++;
            if (attempts < 2) throw new HttpRequestException("retry me");
            return Task.CompletedTask;
        });
        attempts.Should().Be(2);
    }

    [Fact]
    public async Task ExecuteAsync_ZeroRetries_NoRetryOnFailure()
    {
        var policy = new RpcRetryPolicy(0, 10, 100, 30000); // 0 retries, high threshold
        int attempts = 0;
        var act = async () => await policy.ExecuteAsync("https://rpc.test", () =>
        {
            attempts++;
            throw new HttpRequestException("fail once");
#pragma warning disable CS0162
            return Task.FromResult(0);
#pragma warning restore CS0162
        });
        await act.Should().ThrowAsync<HttpRequestException>();
        attempts.Should().Be(1);
    }
}
