using System.Security.Cryptography;
using System.Text;
using System.Collections.Concurrent;

namespace TrainingAndAssessmentWebAPI.Services;

public sealed class QuizCoordinatorSessionStore(IConfiguration configuration)
{
    private const string DefaultPasswordHash = "CC0B3109F6713C8732BAF4D6AC675D75D43B1E78EF951E0D48003BD5332C7E17";
    private const string DefaultCoordinatorUsername = "QCoordinator";
    private const string CoordinatorAccountPrefix = "QUIZ_COORDINATOR.";
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    private readonly ConcurrentDictionary<string, byte> revokedSessions = new(StringComparer.Ordinal);

    public sealed record CoordinatorSession(string AccountId, long LoginHistoryId);

    public bool IsCoordinatorUsername(string? username)
    {
        var configuredUsername = configuration["QuizCoordinator:Username"] ?? DefaultCoordinatorUsername;
        return !string.IsNullOrWhiteSpace(username)
            && string.Equals(username.Trim(), configuredUsername, StringComparison.OrdinalIgnoreCase);
    }

    public CoordinatorSession? TryCreateSession(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || password is null) return null;
        var configuredHash = configuration["QuizCoordinator:PasswordHash"] ?? DefaultPasswordHash;
        if (!IsCoordinatorUsername(username)) return null;

        byte[] expectedHash;
        try { expectedHash = Convert.FromHexString(configuredHash); }
        catch (FormatException) { return null; }
        var actualHash = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        if (expectedHash.Length != actualHash.Length || !CryptographicOperations.FixedTimeEquals(actualHash, expectedHash)) return null;

        var expiresAt = DateTimeOffset.UtcNow.Add(SessionLifetime).ToUnixTimeSeconds();
        var payload = CoordinatorAccountPrefix + expiresAt;
        var signature = HMACSHA256.HashData(GetSigningKey(configuredHash), Encoding.UTF8.GetBytes(payload));
        var accountId = $"{payload}.{Convert.ToHexString(signature)}";
        return new CoordinatorSession(accountId, expiresAt);
    }

    public bool IsActive(string accountId, long sessionId)
    {
        if (sessionId <= 0 || !accountId.StartsWith(CoordinatorAccountPrefix, StringComparison.Ordinal) || revokedSessions.ContainsKey(accountId)) return false;
        var separator = accountId.IndexOf('.', CoordinatorAccountPrefix.Length);
        if (separator < 0 || !long.TryParse(accountId.AsSpan(CoordinatorAccountPrefix.Length, separator - CoordinatorAccountPrefix.Length), out var expiresAt)
            || expiresAt != sessionId || expiresAt <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            || expiresAt > DateTimeOffset.UtcNow.Add(SessionLifetime).AddMinutes(1).ToUnixTimeSeconds()) return false;
        byte[] suppliedSignature;
        try { suppliedSignature = Convert.FromHexString(accountId[(separator + 1)..]); }
        catch (FormatException) { return false; }
        var configuredHash = configuration["QuizCoordinator:PasswordHash"] ?? DefaultPasswordHash;
        var expectedSignature = HMACSHA256.HashData(GetSigningKey(configuredHash),
            Encoding.UTF8.GetBytes(CoordinatorAccountPrefix + expiresAt));
        return suppliedSignature.Length == expectedSignature.Length && CryptographicOperations.FixedTimeEquals(suppliedSignature, expectedSignature);
    }

    public bool IsCoordinatorAccount(string accountId) => accountId.StartsWith(CoordinatorAccountPrefix, StringComparison.Ordinal);

    public bool RevokeSession(string accountId, long sessionId)
    {
        if (!IsActive(accountId, sessionId)) return false;
        revokedSessions.TryAdd(accountId, 0);
        return true;
    }

    private byte[] GetSigningKey(string passwordHash)
    {
        var configuredSigningKey = configuration["QuizCoordinator:SessionSigningKey"];
        return SHA256.HashData(Encoding.UTF8.GetBytes(configuredSigningKey ?? passwordHash));
    }
}
