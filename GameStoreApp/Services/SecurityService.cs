using System;
using System.Security.Cryptography;
using System.Text;

namespace GameStoreApp.Services;

public static class SecurityService
{
    private const string BlockedPrefix = "[BLOCKED]:";

    public static string HashPassword(string plainPassword)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainPassword.Trim()));
        return Convert.ToHexStringLower(bytes);
    }

    public static bool VerifyPassword(string plainPassword, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash))
            return false;

        string cleanHash = storedHash.StartsWith(BlockedPrefix, StringComparison.Ordinal)
            ? storedHash[BlockedPrefix.Length..]
            : storedHash;

        string computed = HashPassword(plainPassword);
        return string.Equals(computed, cleanHash, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsAccountBlocked(string storedHash)
        => storedHash.StartsWith(BlockedPrefix, StringComparison.Ordinal);

    public static string ToggleBlockedHash(string storedHash, bool shouldBlock)
    {
        bool currentlyBlocked = IsAccountBlocked(storedHash);
        if (shouldBlock && !currentlyBlocked)
            return BlockedPrefix + storedHash;
        if (!shouldBlock && currentlyBlocked)
            return storedHash[BlockedPrefix.Length..];
        return storedHash;
    }
}
