using System.Numerics;
using FibonacciApi.Metrics;
using FibonacciApi.Options;
using Microsoft.Extensions.Options;

namespace FibonacciApi.Services;

/// <summary>
/// Computes F(n) iteratively, storing intermediate pairs (F(k), F(k-1)) in the
/// cache at every <see cref="FibonacciOptions.CheckpointStep"/> interval.
/// A later request resumes from the nearest cached checkpoint, capping work to
/// at most <see cref="FibonacciOptions.CheckpointStep"/> iterations for any n.
/// </summary>
public sealed class CheckpointComputeStrategy : IFibonacciComputeStrategy
{
    private readonly ICacheService cache;
    private readonly FibonacciOptions options;
    private readonly FibonacciMetrics metrics;
    private readonly ILogger<CheckpointComputeStrategy> logger;

    private const string CheckpointPrefix = "fib_ckpt:";

    public CheckpointComputeStrategy(
        ICacheService cache,
        IOptions<FibonacciOptions> options,
        FibonacciMetrics metrics,
        ILogger<CheckpointComputeStrategy> logger)
    {
        this.cache   = cache;
        this.options = options.Value;
        this.metrics = metrics;
        this.logger  = logger;
    }

    public string Compute(int n)
    {
        int step = options.CheckpointStep;

        if (n == 0) return "0";
        if (n == 1) return "1";

        int candidateIndex = (n / step) * step;
        (BigInteger prev, BigInteger curr, int resolvedIndex, bool checkpointHit) =
            FindNearestCheckpoint(candidateIndex, step);

        int startAt = resolvedIndex == 0 ? 2 : resolvedIndex + 1;

        if (checkpointHit)
        {
            metrics.CheckpointHits.Inc();
            logger.LogDebug("Checkpoint hit at index {CheckpointIndex} for F({N})", resolvedIndex, n);
        }
        else
        {
            metrics.CheckpointMisses.Inc();
            logger.LogDebug("No checkpoint found for F({N}) — starting from zero", n);
        }

        if (resolvedIndex == n && checkpointHit)
            return curr.ToString();

        for (int i = startAt; i <= n; i++)
        {
            BigInteger next = prev + curr;
            prev = curr;
            curr = next;

            if (i % step == 0)
                StoreCheckpoint(i, curr, prev);
        }

        return curr.ToString();
    }

    /// <summary>
    /// Probes downward from <paramref name="candidateIndex"/> in steps until a
    /// cached checkpoint pair is found, or falls back to the base case (n=0/1).
    /// Returns (F(k-1), F(k), resolvedIndex, wasHit).
    /// </summary>
    private (BigInteger prev, BigInteger curr, int resolvedIndex, bool hit) FindNearestCheckpoint(
        int candidateIndex, int step)
    {
        int index = candidateIndex;

        while (index > 0)
        {
            if (cache.TryGet<(BigInteger, BigInteger)>($"{CheckpointPrefix}{index}", out var pair))
                return (pair.Item1, pair.Item2, index, true);

            index -= step;
        }

        return (BigInteger.Zero, BigInteger.One, 0, false);
    }

    private void StoreCheckpoint(int index, BigInteger curr, BigInteger prev)
        => cache.Set($"{CheckpointPrefix}{index}", (curr, prev));
}
