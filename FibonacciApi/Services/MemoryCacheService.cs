using Microsoft.Extensions.Caching.Memory;

namespace FibonacciApi.Services;

/// <summary>
/// In-process cache implementation backed by ASP.NET Core's IMemoryCache.
/// 
/// To switch to Redis, create a RedisCacheService that implements ICacheService
/// using StackExchange.Redis, then change ONE line in Program.cs:
///   builder.Services.AddSingleton&lt;ICacheService, RedisCacheService&gt;();
/// 
/// No TTL is set because Fibonacci numbers are purely deterministic —
/// F(n) will always return the same value, so entries never need expiring.
/// </summary>
public class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache memoryCache;

    public MemoryCacheService(IMemoryCache memoryCache)
    {
        this.memoryCache = memoryCache;
    }

    /// <inheritdoc/>
    public bool TryGet<T>(string key, out T? value)
    {
        return memoryCache.TryGetValue(key, out value);
    }

    /// <inheritdoc/>
    public void Set<T>(string key, T value)
    {
        // No expiration — Fibonacci values are immutable and safe to cache indefinitely.
        memoryCache.Set(key, value);
    }
}
