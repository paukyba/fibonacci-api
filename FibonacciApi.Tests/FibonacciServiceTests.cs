using FibonacciApi.Metrics;
using FibonacciApi.Options;
using FibonacciApi.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FibonacciApi.Tests;

public class FibonacciServiceTests
{
    private static ICacheService BuildCache() =>
        new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()));

    private static FibonacciService BuildService(IFibonacciComputeStrategy strategy)
    {
        return new FibonacciService(
            BuildCache(),
            strategy,
            new FibonacciMetrics(),
            NullLogger<FibonacciService>.Instance);
    }

    private static CheckpointComputeStrategy BuildCheckpointStrategy(int step = 50) =>
        new(BuildCache(),
            Microsoft.Extensions.Options.Options.Create(
                new FibonacciOptions { CheckpointCachingEnabled = true, CheckpointStep = step }),
            new FibonacciMetrics(),
            NullLogger<CheckpointComputeStrategy>.Instance);

    [Theory]
    [InlineData(0,   "0")]
    [InlineData(1,   "1")]
    [InlineData(10,  "55")]
    [InlineData(100, "354224848179261915075")]
    public void Compute_ScratchStrategy_ReturnsCorrectValue(int n, string expected)
    {
        var sut = BuildService(new ScratchComputeStrategy());
        Assert.Equal(expected, sut.ComputeFibonacciNumber(n));
    }

    [Theory]
    [InlineData(0,   "0")]
    [InlineData(1,   "1")]
    [InlineData(10,  "55")]
    [InlineData(100, "354224848179261915075")]
    public void Compute_CheckpointStrategy_ReturnsCorrectValue(int n, string expected)
    {
        var sut = BuildService(BuildCheckpointStrategy());
        Assert.Equal(expected, sut.ComputeFibonacciNumber(n));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(100)]
    public void Compute_CalledTwice_ReturnsSameResult(int n)
    {
        var sut    = BuildService(new ScratchComputeStrategy());
        var first  = sut.ComputeFibonacciNumber(n);
        var second = sut.ComputeFibonacciNumber(n);
        Assert.Equal(first, second);
    }
}