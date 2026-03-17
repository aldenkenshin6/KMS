using Ixnas.AltchaNet;
using System.Security.Cryptography;

namespace KMS_Project.Services.Sessions;

// In-memory store — exact copy from official docs
public class InMemoryAltchaStore : IAltchaChallengeStore
{
    private class StoredChallenge
    {
        public string Challenge { get; set; }
        public DateTimeOffset ExpiryUtc { get; set; }
    }

    private readonly List<StoredChallenge> _stored = new List<StoredChallenge>();

    public Task Store(string challenge, DateTimeOffset expiryUtc)
    {
        _stored.Add(new StoredChallenge { Challenge = challenge, ExpiryUtc = expiryUtc });
        return Task.CompletedTask;
    }

    public Task<bool> Exists(string challenge)
    {
        _stored.RemoveAll(x => x.ExpiryUtc <= DateTimeOffset.UtcNow);
        var exists = _stored.Exists(x => x.Challenge == challenge);
        return Task.FromResult(exists);
    }
}

public class KmsAltchaService
{
    private readonly AltchaService _altcha;

    public KmsAltchaService(IConfiguration config)
    {
        var key = Convert.FromBase64String(config["Altcha:Key"]);
        IAltchaChallengeStore store;

        try
        {
            // Try to use Redis
            var redisConnection = config["Redis:Connection"];
            store = new RedisAltchaStore(redisConnection);
        }
        catch (Exception ex)
        {
            // If Redis fails, fallback to in-memory
            Console.WriteLine($"Warning: Redis connection failed. Using InMemoryAltchaStore. {ex.Message}");
            store = new InMemoryAltchaStore();
        }

        _altcha = Altcha.CreateServiceBuilder()
                        .UseSha256(key)
                        .UseStore(store)
                        .Build();
    }

    public AltchaChallenge CreateChallenge() => _altcha.Generate();

    public async Task<bool> ValidateAsync(string payload)
    {
        if (string.IsNullOrEmpty(payload)) return false;
        var result = await _altcha.Validate(payload);
        return result.IsValid;
    }
}
