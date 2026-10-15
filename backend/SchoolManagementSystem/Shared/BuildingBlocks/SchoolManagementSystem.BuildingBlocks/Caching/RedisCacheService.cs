using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace SchoolManagementSystem.BuildingBlocks.Caching;

/// <summary>
/// Redis Cache service implementation supporting safe cache-aside with fallback to database.
/// </summary>
public sealed class RedisCacheService : IRedisCacheService
{
    private readonly IConnectionMultiplexer? _connectionMultiplexer;
    private readonly ILogger<RedisCacheService> _logger;
    private readonly RedisCacheOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;

    public RedisCacheService(
        IConnectionMultiplexer? connectionMultiplexer,
        IOptions<RedisCacheOptions> options,
        ILogger<RedisCacheService> logger)
    {
        _connectionMultiplexer = connectionMultiplexer;
        _logger = logger;
        _options = options.Value;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public bool IsConnected
    {
        get
        {
            try
            {
                return _connectionMultiplexer != null && _connectionMultiplexer.IsConnected;
            }
            catch
            {
                return false;
            }
        }
    }

    private IDatabase? GetDatabase()
    {
        if (_connectionMultiplexer == null || !_connectionMultiplexer.IsConnected)
        {
            return null;
        }

        try
        {
            return _connectionMultiplexer.GetDatabase();
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Failed to obtain Redis database: {Message}", ex.Message);
            return null;
        }
    }

    private string BuildKey(string key)
    {
        if (string.IsNullOrEmpty(_options.KeyPrefix))
            return key;

        return key.StartsWith(_options.KeyPrefix, StringComparison.OrdinalIgnoreCase)
            ? key
            : $"{_options.KeyPrefix}{key}";
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var db = GetDatabase();
        if (db == null)
            return default;

        var fullKey = BuildKey(key);

        try
        {
            RedisValue value = await db.StringGetAsync(fullKey).ConfigureAwait(false);
            if (!value.HasValue)
                return default;

            return JsonSerializer.Deserialize<T>(value.ToString(), _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Redis GetAsync error for key '{Key}': {Message}", fullKey, ex.Message);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (value == null)
            return;

        var db = GetDatabase();
        if (db == null)
            return;

        var fullKey = BuildKey(key);
        var effectiveTtl = expiry ?? _options.DefaultExpiration;

        try
        {
            var json = JsonSerializer.Serialize(value, _jsonOptions);
            await db.StringSetAsync(fullKey, json, effectiveTtl).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Redis SetAsync error for key '{Key}': {Message}", fullKey, ex.Message);
        }
    }

    public async Task<bool> RemoveAsync(string key, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var db = GetDatabase();
        if (db == null)
            return false;

        var fullKey = BuildKey(key);

        try
        {
            return await db.KeyDeleteAsync(fullKey).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Redis RemoveAsync error for key '{Key}': {Message}", fullKey, ex.Message);
            return false;
        }
    }

    public async Task RemoveByPatternAsync(string pattern, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        if (_connectionMultiplexer == null || !_connectionMultiplexer.IsConnected)
            return;

        var fullPattern = BuildKey(pattern);

        try
        {
            var endpoints = _connectionMultiplexer.GetEndPoints();
            var db = _connectionMultiplexer.GetDatabase();

            foreach (var ep in endpoints)
            {
                var server = _connectionMultiplexer.GetServer(ep);
                if (!server.IsConnected || server.IsReplica)
                    continue;

                var keysToDelete = new List<RedisKey>();
                // server.KeysAsync internally uses the SCAN command, never KEYS *
                await foreach (var key in server.KeysAsync(pattern: fullPattern, pageSize: 250).WithCancellation(ct).ConfigureAwait(false))
                {
                    keysToDelete.Add(key);
                    if (keysToDelete.Count >= 250)
                    {
                        await db.KeyDeleteAsync(keysToDelete.ToArray()).ConfigureAwait(false);
                        keysToDelete.Clear();
                    }
                }

                if (keysToDelete.Count > 0)
                {
                    await db.KeyDeleteAsync(keysToDelete.ToArray()).ConfigureAwait(false);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Redis RemoveByPatternAsync error for pattern '{Pattern}': {Message}", fullPattern, ex.Message);
        }
    }

    public Task RemoveByPrefixAsync(string prefix, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
        var pattern = prefix.EndsWith('*') ? prefix : $"{prefix}*";
        return RemoveByPatternAsync(pattern, ct);
    }

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? expiry = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(factory);

        var cached = await GetAsync<T>(key, ct).ConfigureAwait(false);
        if (cached is not null)
        {
            return cached;
        }

        var result = await factory(ct).ConfigureAwait(false);

        if (result is not null)
        {
            await SetAsync(key, result, expiry, ct).ConfigureAwait(false);
        }

        return result;
    }
}
