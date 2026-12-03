using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using PsVTBOutService.Configuration;

namespace PsVTBOutService.Services

{
    public interface ITokenCache
    {
        Task<string> GetTokenAsync();
        Task SetTokenAsync(string token, int expiresIn);
        Task InvalidateTokenAsync();
    }
    /// <summary>
    /// Token cache using IMemoryCache with automatic expiration
    /// </summary>
    public class TokenCache(IMemoryCache _cache, ILogger<TokenCache> _logger, IOptions<VTBOptions> _options) : ITokenCache
    {
        private const string TOKEN_KEY = "vtb_access_token";

        public Task<string> GetTokenAsync()
        {
            if (_cache.TryGetValue<string>(TOKEN_KEY, out var token))
            {
                _logger.LogDebug("Token retrieved from cache");
                return Task.FromResult(token ?? "");
            }

            _logger.LogDebug("Token not found in cache");
            return Task.FromResult("");
        }

        public Task SetTokenAsync(string token, int expiresIn)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ArgumentException("Token cannot be null or empty", nameof(token));
            }

            if (expiresIn <= 0)
            {
                throw new ArgumentException("Expiration time must be positive", nameof(expiresIn));
            }

            // Кэшируем на меньшее время для безопасности
            var cacheDuration = _options.Value.ExpireCacheTimeSeconds;

            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromSeconds(cacheDuration))
                .SetPriority(CacheItemPriority.High)
                .RegisterPostEvictionCallback((key, value, reason, state) =>
                {
                    _logger.LogDebug("Token evicted from cache. Reason: {Reason}", reason);
                });

            _cache.Set(TOKEN_KEY, token, cacheOptions);

            _logger.LogInformation(
                "Token cached for {CacheDuration}s (API TTL: {ApiTTL}s)",
                cacheDuration,
                expiresIn);

            return Task.CompletedTask;
        }

        public Task InvalidateTokenAsync()
        {
            _cache.Remove(TOKEN_KEY);
            _logger.LogInformation("Token cache invalidated");
            return Task.CompletedTask;
        }
    }
}
