using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace SchoolManagementSystem.BuildingBlocks.Caching;

/// <summary>
/// Service collection extensions for configuring Redis Cache.
/// </summary>
public static class RedisServiceCollectionExtensions
{
    /// <summary>
    /// Adds and configures Redis Cache with singleton IConnectionMultiplexer and IRedisCacheService.
    /// Strictly requires a valid connection string from configuration or environment variable.
    /// </summary>
    public static IServiceCollection AddRedisCache(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<RedisCacheOptions>? configureOptions = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        // 1. Resolve connection string from ConnectionStrings:Redis, ConnectionStrings__Redis, or Redis:ConnectionString
        var connectionString = configuration.GetConnectionString("Redis")
            ?? configuration["ConnectionStrings:Redis"]
            ?? configuration["ConnectionStrings__Redis"]
            ?? configuration["Redis:ConnectionString"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Redis configuration is missing. Expected connection string under 'ConnectionStrings:Redis' or environment variable 'ConnectionStrings__Redis'.");
        }

        // 2. Configure options
        services.Configure<RedisCacheOptions>(options =>
        {
            options.ConnectionString = connectionString;

            var defaultTtlStr = configuration["Redis:DefaultTtlSeconds"];
            if (!string.IsNullOrWhiteSpace(defaultTtlStr) && int.TryParse(defaultTtlStr, out var ttl) && ttl > 0)
            {
                options.DefaultExpiration = TimeSpan.FromSeconds(ttl);
            }

            var prefix = configuration["Redis:KeyPrefix"];
            if (!string.IsNullOrWhiteSpace(prefix))
            {
                options.KeyPrefix = prefix;
            }

            configureOptions?.Invoke(options);
        });

        // 3. Register singleton IConnectionMultiplexer
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<RedisCacheOptions>>().Value;
            var connStr = options.ConnectionString ?? connectionString;

            var configOptions = ConfigurationOptions.Parse(connStr);
            configOptions.AbortOnConnectFail = false;
            configOptions.ConnectTimeout = options.ConnectTimeoutMs;
            configOptions.SyncTimeout = options.SyncTimeoutMs;

            // Enforce SSL when communicating with cloud Redis endpoints such as Upstash
            if (connStr.Contains("upstash.io", StringComparison.OrdinalIgnoreCase))
            {
                configOptions.Ssl = true;
            }

            return ConnectionMultiplexer.Connect(configOptions);
        });

        // 4. Register IRedisCacheService singleton
        services.AddSingleton<IRedisCacheService, RedisCacheService>();

        return services;
    }
}
