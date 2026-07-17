using System;
using System.Security.Cryptography;
using System.Text;

namespace PipeFlow.Save
{
    /// <summary>
    /// HMAC-SHA256 over the serialized save, used to DETECT tampering/corruption — not
    /// to prevent it. The key ships in the binary, so this is honest integrity checking,
    /// not DRM: a save whose hash doesn't match is treated as corrupt and recovered from
    /// the backup. Do not store real secrets in the key.
    /// </summary>
    public static class SaveIntegrity
    {
        private static readonly byte[] Key = Encoding.UTF8.GetBytes("Rootbound.v1.save.integrity.key");

        public static string Compute(string payload)
        {
            using var hmac = new HMACSHA256(Key);
            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            return Convert.ToBase64String(hash);
        }

        public static bool Verify(string payload, string expectedHash)
        {
            if (string.IsNullOrEmpty(expectedHash)) return false;
            string actual = Compute(payload);
            if (actual.Length != expectedHash.Length) return false;

            // Length-constant compare — fine for a local integrity check.
            int diff = 0;
            for (int i = 0; i < actual.Length; i++) diff |= actual[i] ^ expectedHash[i];
            return diff == 0;
        }
    }
}
