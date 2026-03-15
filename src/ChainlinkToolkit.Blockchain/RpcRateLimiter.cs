using System.Collections.Concurrent;

namespace ChainlinkToolkit.Blockchain;

/// <summary>
/// Per-endpoint RPC rate limiter that enforces both concurrency limits (via semaphore)
/// and requests-per-second limits (via a sliding-window token bucket).
/// </summary>
public sealed class RpcRateLimiter
{
    private readonly int _maxConcurrentPerEndpoint;
    private readonly int _maxRequestsPerSecond;
    private readonly ConcurrentDictionary<string, EndpointLimiter> _limiters = new();

    public RpcRateLimiter(int maxConcurrentPerEndpoint = 10, int maxRequestsPerSecond = 25)
    {
        _maxConcurrentPerEndpoint = maxConcurrentPerEndpoint;
        _maxRequestsPerSecond = maxRequestsPerSecond;
    }

    /// <summary>
    /// Acquires a rate-limit permit for the given RPC URL.
    /// Returns an <see cref="IDisposable"/> that releases the concurrency semaphore when disposed.
    /// The caller should dispose the returned handle after the RPC call completes.
    /// </summary>
    public async Task<IDisposable> AcquireAsync(string rpcUrl, CancellationToken ct = default)
    {
        var limiter = _limiters.GetOrAdd(rpcUrl, _ =>
            new EndpointLimiter(_maxConcurrentPerEndpoint, _maxRequestsPerSecond));

        await limiter.WaitAsync(ct);
        return new RateLimitReleaser(limiter);
    }

    private sealed class EndpointLimiter
    {
        private readonly SemaphoreSlim _concurrencySemaphore;
        private readonly int _maxRequestsPerSecond;
        private readonly object _windowLock = new();
        private readonly Queue<long> _requestTimestamps = new();

        public EndpointLimiter(int maxConcurrent, int maxRequestsPerSecond)
        {
            _concurrencySemaphore = new SemaphoreSlim(maxConcurrent, maxConcurrent);
            _maxRequestsPerSecond = maxRequestsPerSecond;
        }

        public async Task WaitAsync(CancellationToken ct)
        {
            // Wait for a concurrency slot
            await _concurrencySemaphore.WaitAsync(ct);

            // Wait for a rate-limit permit (sliding window)
            while (true)
            {
                ct.ThrowIfCancellationRequested();

                int delayMs;
                lock (_windowLock)
                {
                    var now = Environment.TickCount64;
                    var windowStart = now - 1000; // 1-second sliding window

                    // Evict timestamps older than the window
                    while (_requestTimestamps.Count > 0 && _requestTimestamps.Peek() <= windowStart)
                    {
                        _requestTimestamps.Dequeue();
                    }

                    if (_requestTimestamps.Count < _maxRequestsPerSecond)
                    {
                        _requestTimestamps.Enqueue(now);
                        return; // permit granted
                    }

                    // Calculate how long to wait until the oldest timestamp falls out of the window
                    var oldest = _requestTimestamps.Peek();
                    delayMs = (int)(oldest - windowStart);
                    if (delayMs <= 0) delayMs = 1;
                }

                await Task.Delay(delayMs, ct);
            }
        }

        public void Release()
        {
            _concurrencySemaphore.Release();
        }
    }

    private sealed class RateLimitReleaser : IDisposable
    {
        private readonly EndpointLimiter _limiter;
        private bool _disposed;

        public RateLimitReleaser(EndpointLimiter limiter)
        {
            _limiter = limiter;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                _limiter.Release();
            }
        }
    }
}
