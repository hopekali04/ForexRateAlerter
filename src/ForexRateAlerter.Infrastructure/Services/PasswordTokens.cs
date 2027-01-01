using System.Security.Cryptography;
using System.Text;
using ForexRateAlerter.Core.Models;
using Microsoft.IdentityModel.Tokens;

namespace ForexRateAlerter.Infrastructure.Services
{
    /// <summary>
    /// Signed values tied to a user's current password, so changing the password cancels all of them.
    /// Nothing has to be stored, which also means a reset link works only once.
    /// </summary>
    public static class PasswordTokens
    {
        public const string SessionClaim = "pwd";

        public static string CreateReset(User user, string key, DateTimeOffset expires)
        {
            var payload = $"{user.Id}.{expires.ToUnixTimeSeconds()}";
            return $"{payload}.{Sign(key, $"reset.{payload}.{user.PasswordHash}")}";
        }

        /// <summary>The user the token claims to be for. Unverified: check it with <see cref="IsValidReset"/>.</summary>
        public static int? ReadUserId(string token) =>
            int.TryParse(token.Split('.')[0], out var id) ? id : null;

        public static bool IsValidReset(string token, User user, string key, DateTimeOffset now)
        {
            var parts = token.Split('.');
            return parts.Length == 3
                && long.TryParse(parts[1], out var expires)
                && expires > now.ToUnixTimeSeconds()
                && Matches(parts[2], Sign(key, $"reset.{user.Id}.{parts[1]}.{user.PasswordHash}"));
        }

        /// <summary>Goes into the sign-in token, so that a password reset ends existing sessions.</summary>
        public static string SessionStamp(string passwordHash, string key) => Sign(key, $"session.{passwordHash}");

        public static bool Matches(string? actual, string expected) =>
            actual != null
            && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(actual), Encoding.UTF8.GetBytes(expected));

        private static string Sign(string key, string value) =>
            Base64UrlEncoder.Encode(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(value)));
    }
}
