using Microsoft.Extensions.Options;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Interfaces;
using StackExchange.Redis;

namespace TradingPlatform.Infrastructure.Caching
{
    public class CacheService(IConnectionMultiplexer redis, IOptions<CacheSettings> cacheOptions) : ICacheService
    {
        private readonly IDatabase _database = redis.GetDatabase();
        private readonly TimeSpan _ttl = TimeSpan.FromMinutes(cacheOptions.Value.IdempotencyTtlMinutes);

        public async Task<string?> GetAsync(string key)
        {
            return await _database.StringGetAsync(key);
        }

        public async Task SetAsync(string key, string value)
        {
            await _database.StringSetAsync(key, value, _ttl);
        }
    }
}
