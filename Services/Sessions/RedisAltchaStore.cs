using Ixnas.AltchaNet;
using StackExchange.Redis;
using System;
using System.Threading.Tasks;

namespace KMS_Project.Services.Sessions
{
    public class RedisAltchaStore : IAltchaChallengeStore
    {
        private readonly IDatabase _db;

        public RedisAltchaStore(string connectionString)
        {
            var options = ConfigurationOptions.Parse(connectionString);
            options.AbortOnConnectFail = false; // retry instead of crashing
            var redis = ConnectionMultiplexer.Connect(options);
            _db = redis.GetDatabase();
        }

        public Task Store(string challenge, DateTimeOffset expiryUtc)
        {
            var expiry = expiryUtc - DateTimeOffset.UtcNow;
            return _db.StringSetAsync(challenge, "1", expiry);
        }

        public async Task<bool> Exists(string challenge)
        {
            return await _db.KeyExistsAsync(challenge);
        }
    }
}