using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace PsVTBOutService.Services
{
    public interface IRedisCacheService
    {
        Task SetAsync<T>(string key, T value, TimeSpan? ttl = null);
        Task<T?> GetAsync<T>(string key);
        Task RemoveAsync(string key);
    }
    public class RedisCacheService : IRedisCacheService
    {
        private readonly IDistributedCache _cache;

        public RedisCacheService(IDistributedCache cache)
        {
            _cache = cache;
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan? ttl = null)
        {
            var json = JsonSerializer.Serialize(value);

            var options = new DistributedCacheEntryOptions();


            // 🔥 БЕСКОНЕЧНО, если ttl == null
            if (ttl.HasValue)
            {
                options.SetAbsoluteExpiration(ttl.Value);
                options.AbsoluteExpirationRelativeToNow = ttl.Value;
            }

            await _cache.SetStringAsync(key, json, options);
        }

        public async Task<T?> GetAsync<T>(string key)
        {
            var json = await _cache.GetStringAsync(key);

            if (json is null)
                return default;

            return JsonSerializer.Deserialize<T>(json);
        }

        public async Task RemoveAsync(string key)
        {
            await _cache.RemoveAsync(key);
        }
    }
}
