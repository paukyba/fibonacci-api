namespace FibonacciApi.Services;

/// <summary>
/// Abstraction for a key/value cache.
/// Programming to this interface (Strategy Pattern) allows swapping the
/// underlying cache implementation (e.g. IMemoryCache → Redis) by changing
/// a single registration line in Program.cs without touching any other code.
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Attempts to retrieve a cached value by key.
    /// Returns true and populates <paramref name="value"/> on a cache hit.
    /// </summary>
    bool TryGet<T>(string key, out T? value);

    /// <summary>
    /// Stores a value in the cache under the given key.
    /// Fibonacci values are deterministic so no TTL is applied — entries live forever.
    /// </summary>
    void Set<T>(string key, T value);
}
