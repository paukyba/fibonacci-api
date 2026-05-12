using System.Diagnostics;
using FibonacciApi.Metrics;

namespace FibonacciApi.Services;

/// <summary>
/// Orchestrates Fibonacci computation:
///   - Checks / populates the result cache (O(1) on cache hit).
///   - Records Prometheus metrics and structured log entries.
///   - Delegates the actual computation to <see cref="IFibonacciComputeStrategy"/>.
///
/// The strategy is chosen once at startup in Program.cs based on
/// FibonacciOptions.CheckpointCachingEnabled and injected here as a singleton.
/// To switch strategies update the config and restart the application.
/// </summary>
public class FibonacciService
{
    private readonly ICacheService cache;
    private readonly IFibonacciComputeStrategy strategy;
    private readonly FibonacciMetrics metrics;
    private readonly ILogger<FibonacciService> logger;

    private const string ResultPrefix = "fib:";

    public FibonacciService(
        ICacheService cache,
        IFibonacciComputeStrategy strategy,
        FibonacciMetrics metrics,
        ILogger<FibonacciService> logger)
    {
        this.cache    = cache;
        this.strategy = strategy;
        this.metrics  = metrics;
        this.logger   = logger;
    }

    /// <summary>Returns the nth Fibonacci number as a string.</summary>
    public string ComputeFibonacciNumber(int n)
    {
        string resultKey = $"{ResultPrefix}{n}";

        if (cache.TryGet<string>(resultKey, out var cached) && cached is not null)
        {
            metrics.ResultCacheHits.Inc();
            logger.LogDebug("Cache hit for F({N})", n);
            return cached;
        }

        metrics.ResultCacheMisses.Inc();
        logger.LogDebug("Cache miss for F({N}) — computing", n);

        var sw     = Stopwatch.StartNew();
        var result = strategy.Compute(n);
        sw.Stop();

        metrics.ComputationDuration.Observe(sw.Elapsed.TotalSeconds);
        logger.LogInformation(
            "Computed F({N}) in {ElapsedMs:F3} ms using {Strategy}",
            n, sw.Elapsed.TotalMilliseconds, strategy.GetType().Name);

        cache.Set(resultKey, result);
        return result;
    }
}