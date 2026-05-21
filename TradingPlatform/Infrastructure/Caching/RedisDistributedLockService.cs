using StackExchange.Redis;
using TradingPlatform.Application.Interfaces;

namespace TradingPlatform.Infrastructure.Caching
{
    public class RedisDistributedLockService(IConnectionMultiplexer redis) : IDistributedLockService
    {
        private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(50);
        private static readonly TimeSpan AcquireTimeout = TimeSpan.FromSeconds(30);

        // Releases the lock only if the token still matches — prevents releasing another instance's lock
        private const string ReleaseScript =
            "if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end";

        public async Task<IAsyncDisposable> AcquireAsync(string key, TimeSpan expiry)
        {
            var db = redis.GetDatabase();
            var token = Guid.NewGuid().ToString("N");
            var deadline = DateTime.UtcNow.Add(AcquireTimeout);

            while (DateTime.UtcNow < deadline)
            {
                if (await db.StringSetAsync(key, token, expiry, When.NotExists))
                    return new LockHandle(db, key, token);

                await Task.Delay(RetryDelay);
            }

            throw new TimeoutException(
                $"Could not acquire distributed lock '{key}' within {AcquireTimeout.TotalSeconds}s.");
        }

        private sealed class LockHandle(IDatabase db, string key, string token) : IAsyncDisposable
        {
            public async ValueTask DisposeAsync()
            {
                await db.ScriptEvaluateAsync(
                    ReleaseScript,
                    [(RedisKey)key],
                    [(RedisValue)token]);
            }
        }
    }
}
