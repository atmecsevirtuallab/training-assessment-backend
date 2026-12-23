using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace TrainingAndAssessmentWebAPI.Services;

public sealed class QuizCoordinatorSessionStore(IConfiguration configuration)
{
    private const string DefaultPasswordHash = "CC0B3109F6713C8732BAF4D6AC675D75D43B1E78EF951E0D48003BD5332C7E17";
    private const string CoordinatorAccountId = "QUIZ_COORDINATOR";
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    private readonly ConcurrentDictionary<long, DateTimeOffset> _sessions = new();

    public long? TryCreateSession(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || password is null) return null;
        var configuredHash = configuration["QuizCoordinator:PasswordHash"] ?? DefaultPasswordHash;
        if (!string.Equals(username.Trim(), "coordinator", StringComparison.OrdinalIgnoreCase)) return null;

        byte[] expectedHash;
        try { expectedHash = Convert.FromHexString(configuredHash); }
        catch (FormatException) { return null; }
        var actualHash = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        if (expectedHash.Length != actualHash.Length || !CryptographicOperations.FixedTimeEquals(actualHash, expectedHash)) return null;

        long sessionId;
        do
        {
            sessionId = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(sizeof(long))) & long.MaxValue;
        } while (sessionId == 0 || !_sessions.TryAdd(sessionId, DateTimeOffset.UtcNow.Add(SessionLifetime)));
        return sessionId;
    }

    public bool IsActive(string accountId, long sessionId)
    {
        if (!string.Equals(accountId, CoordinatorAccountId, StringComparison.Ordinal) || sessionId <= 0) return false;
        if (!_sessions.TryGetValue(sessionId, out var expiresAt)) return false;
        if (expiresAt > DateTimeOffset.UtcNow) return true;
        _sessions.TryRemove(sessionId, out _);
        return false;
    }

    public static string AccountId => CoordinatorAccountId;
}
