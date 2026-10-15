namespace SchoolManagementSystem.BuildingBlocks.Caching;

/// <summary>
/// Configuration options for Redis Cache.
/// </summary>
public sealed class RedisCacheOptions
{
    public const string SectionName = "Redis";

    /// <summary>
    /// Redis connection string (e.g. host:port,password=...,ssl=True).
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Default TTL for cached items when not explicitly specified.
    /// Default is 5 minutes.
    /// </summary>
    public TimeSpan DefaultExpiration { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Optional global key prefix (e.g. "sms:").
    /// </summary>
    public string KeyPrefix { get; set; } = string.Empty;

    /// <summary>
    /// Connection timeout in milliseconds.
    /// Default is 5000ms.
    /// </summary>
    public int ConnectTimeoutMs { get; set; } = 5000;

    /// <summary>
    /// Sync timeout in milliseconds.
    /// Default is 5000ms.
    /// </summary>
    public int SyncTimeoutMs { get; set; } = 5000;
}
