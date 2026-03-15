using System.Collections.Concurrent;

namespace ChainlinkToolkit.Blockchain;

/// <summary>
/// Provides retry with exponential backoff and jitter, plus a simple per-endpoint
/// circuit breaker for RPC calls.
/// </summary>
public class RpcRetryPolicy
{
    private readonly int _maxRetries;
    private readonly int _retryBaseDelayMs;
    private readonly int _circuitBreakerThreshold;
    private readonly int _circuitBreakerDurationMs;
    private readonly ConcurrentDictionary<string, CircuitState> _circuits = new();

    public RpcRetryPolicy(
        int maxRetries,
        int retryBaseDelayMs,
        int circuitBreakerThreshold,
        int circuitBreakerDurationMs)
    {
        _maxRetries = maxRetries;
        _retryBaseDelayMs = retryBaseDelayMs;
        _circuitBreakerThreshold = circuitBreakerThreshold;
        _circuitBreakerDurationMs = circuitBreakerDurationMs;
    }

    /// <summary>
    /// Executes an async function with retry and circuit breaker logic.
    /// </summary>
    public async Task<T> ExecuteAsync<T>(string endpoint, Func<Task<T>> action)
    {
        var circuit = _circuits.GetOrAdd(endpoint, _ => new CircuitState());

        for (int attempt = 0; attempt <= _maxRetries; attempt++)
        {
            EnsureCircuitAllowsRequest(circuit, endpoint);

            try
            {
                var result = await action();
                circuit.RecordSuccess();
                return result;
            }
            catch (Exception ex) when (attempt < _maxRetries && IsTransient(ex))
            {
                circuit.RecordFailure();

                var delay = ComputeDelay(attempt);
                await Task.Delay(delay);
            }
            catch
            {
                circuit.RecordFailure();
                throw;
            }
        }

        // Unreachable, but the compiler needs it
        throw new InvalidOperationException("Retry loop exited unexpectedly.");
    }

    /// <summary>
    /// Executes an async action (no return value) with retry and circuit breaker logic.
    /// </summary>
    public async Task ExecuteAsync(string endpoint, Func<Task> action)
    {
        await ExecuteAsync<object?>(endpoint, async () =>
        {
            await action();
            return null;
        });
    }

    /// <summary>
    /// Returns the current circuit breaker state for an endpoint.
    /// </summary>
    public (string State, int ConsecutiveFailures) GetCircuitInfo(string endpoint)
    {
        if (!_circuits.TryGetValue(endpoint, out var circuit))
            return ("Closed", 0);

        var state = circuit.GetState(_circuitBreakerThreshold, _circuitBreakerDurationMs);
        var failures = circuit.GetConsecutiveFailures();
        return (state.ToString(), failures);
    }

    private void EnsureCircuitAllowsRequest(CircuitState circuit, string endpoint)
    {
        var state = circuit.GetState(_circuitBreakerThreshold, _circuitBreakerDurationMs);

        if (state == CircuitStatus.Open)
        {
            throw new InvalidOperationException(
                $"Circuit breaker is open for endpoint '{endpoint}'. " +
                $"Too many consecutive failures ({_circuitBreakerThreshold}). " +
                $"Retry after {_circuitBreakerDurationMs}ms.");
        }

        // HalfOpen: allow one probe call through (state machine handles transition)
    }

    private int ComputeDelay(int attempt)
    {
        // Exponential backoff: baseDelay * 2^attempt + random jitter in [0, baseDelay)
        var exponentialPart = _retryBaseDelayMs * (1 << attempt);
        var jitter = Random.Shared.Next(0, _retryBaseDelayMs);
        return exponentialPart + jitter;
    }

    private static bool IsTransient(Exception ex)
    {
        if (ex is HttpRequestException)
            return true;
        if (ex is TaskCanceledException)
            return true;
        if (ex is TimeoutException)
            return true;

        var message = ex.Message;
        if (!string.IsNullOrEmpty(message))
        {
            var lower = message.ToLowerInvariant();
            if (lower.Contains("rate limit") ||
                lower.Contains("429") ||
                lower.Contains("timeout") ||
                lower.Contains("connection"))
            {
                return true;
            }
        }

        // Also check inner exceptions
        if (ex.InnerException is not null)
            return IsTransient(ex.InnerException);

        return false;
    }

    private enum CircuitStatus
    {
        Closed,
        Open,
        HalfOpen
    }

    private sealed class CircuitState
    {
        private readonly object _lock = new();
        private int _consecutiveFailures;
        private long _openedAtTicks;
        private bool _halfOpenProbeInFlight;

        public CircuitStatus GetState(int threshold, int durationMs)
        {
            lock (_lock)
            {
                if (_consecutiveFailures < threshold)
                    return CircuitStatus.Closed;

                var elapsed = Environment.TickCount64 - _openedAtTicks;
                if (elapsed < durationMs)
                    return CircuitStatus.Open;

                // Duration has elapsed: allow a single probe (half-open)
                if (!_halfOpenProbeInFlight)
                {
                    _halfOpenProbeInFlight = true;
                    return CircuitStatus.HalfOpen;
                }

                // Another call while probe is in flight — still open
                return CircuitStatus.Open;
            }
        }

        public void RecordSuccess()
        {
            lock (_lock)
            {
                _consecutiveFailures = 0;
                _halfOpenProbeInFlight = false;
            }
        }

        public void RecordFailure()
        {
            lock (_lock)
            {
                _consecutiveFailures++;
                _halfOpenProbeInFlight = false;

                // Record the time when we first hit the threshold
                if (_consecutiveFailures == 1 || _openedAtTicks == 0)
                {
                    _openedAtTicks = Environment.TickCount64;
                }
            }
        }

        public int GetConsecutiveFailures()
        {
            lock (_lock) { return _consecutiveFailures; }
        }
    }
}
