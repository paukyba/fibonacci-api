using Prometheus;

namespace FibonacciApi.Metrics;

/// <summary>
/// Central registry of all Prometheus metrics for the Fibonacci API.
/// Registered as a singleton so counters accumulate for the lifetime of the process.
/// Exposed on GET /metrics for Prometheus scraping.
/// </summary>
public sealed class FibonacciMetrics
{
    // ── Cache ─────────────────────────────────────────────────────────────────

    /// <summary>Total number of times F(n) was served directly from the result cache.</summary>
    public readonly Counter ResultCacheHits = Prometheus.Metrics.CreateCounter(
        "fibonacci_cache_result_hits_total",
        "Number of requests served from the result cache (F(n) already computed).");

    /// <summary>Total number of times F(n) was not in the result cache and had to be computed.</summary>
    public readonly Counter ResultCacheMisses = Prometheus.Metrics.CreateCounter(
        "fibonacci_cache_result_misses_total",
        "Number of requests that required computation (result cache miss).");

    // ── Checkpoint ────────────────────────────────────────────────────────────

    /// <summary>Total number of times computation resumed from a checkpoint rather than from zero.</summary>
    public readonly Counter CheckpointHits = Prometheus.Metrics.CreateCounter(
        "fibonacci_checkpoint_hits_total",
        "Number of computations that resumed from a cached checkpoint.");

    /// <summary>Total number of times no checkpoint was found and computation started from zero.</summary>
    public readonly Counter CheckpointMisses = Prometheus.Metrics.CreateCounter(
        "fibonacci_checkpoint_misses_total",
        "Number of computations that started from zero (no checkpoint available).");

    // ── Computation ───────────────────────────────────────────────────────────

    /// <summary>
    /// Histogram of computation duration in seconds (excludes cache-hit requests).
    /// Buckets are tuned for the expected latency range of iterative BigInteger arithmetic.
    /// </summary>
    public readonly Histogram ComputationDuration = Prometheus.Metrics.CreateHistogram(
        "fibonacci_computation_duration_seconds",
        "Time spent computing F(n), excluding result-cache hits.",
        new HistogramConfiguration
        {
            Buckets = [0.0001, 0.001, 0.005, 0.01, 0.05, 0.1, 0.5, 1.0]
        });
}
