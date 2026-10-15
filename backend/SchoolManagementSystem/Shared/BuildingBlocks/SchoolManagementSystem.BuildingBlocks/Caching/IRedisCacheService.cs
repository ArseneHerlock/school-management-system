namespace SchoolManagementSystem.BuildingBlocks.Caching;

/// <summary>
/// Abstraction for Redis Cache operations supporting the Cache-Aside pattern.
/// </summary>
public interface IRedisCacheService
{
    /// <summary>
    /// Gets a cached item by key. Returns default if not found or if Redis is unavailable.
    /// </summary>
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);

    /// <summary>
    /// Sets a cache item with an optional TTL (Time To Live).
    /// </summary>
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken ct = default);

    /// <summary>
    /// Removes a specific cache item by key.
    /// </summary>
    Task<bool> RemoveAsync(string key, CancellationToken ct = default);

    /// <summary>
    /// Removes multiple cache items matching a pattern using SCAN (never KEYS *).
    /// </summary>
    Task RemoveByPatternAsync(string pattern, CancellationToken ct = default);

    /// <summary>
    /// Removes multiple cache items starting with a given prefix.
    /// </summary>
    Task RemoveByPrefixAsync(string prefix, CancellationToken ct = default);

    /// <summary>
    /// Cache-Aside helper: fetches from cache, or executes the factory to retrieve from DB and caches the result.
    /// </summary>
    Task<T> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan? expiry = null, CancellationToken ct = default);

    /// <summary>
    /// Indicates whether Redis is currently connected and ready.
    /// </summary>
    bool IsConnected { get; }
}
