using System.Security.Cryptography;

namespace Racer.Core;

/// <summary>
/// Typed Crockford Base32 ULID generator following storytold/craft-conventions (craft_id.md).
/// Format: &lt;prefix&gt;_&lt;26 Crockford Base32 chars&gt; (48-bit ms timestamp + 80-bit entropy).
/// </summary>
public static class CraftId
{
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    public static string New(string prefix, DateTimeOffset? timestamp = null)
    {
        long ms = (timestamp ?? DateTimeOffset.UtcNow).ToUnixTimeMilliseconds();
        Span<byte> rand = stackalloc byte[10];
        RandomNumberGenerator.Fill(rand);
        return Encode(prefix, ms, rand);
    }

    public static string Encode(string prefix, long unixMs, ReadOnlySpan<byte> entropy10)
    {
        if (entropy10.Length < 10)
            throw new ArgumentException("ULID encoding requires at least 10 bytes (80 bits) of entropy.", nameof(entropy10));
        Span<char> chars = stackalloc char[26];
        ulong t = (ulong)Math.Max(0, unixMs);
        for (int i = 9; i >= 0; i--) { chars[i] = Alphabet[(int)(t & 31)]; t >>= 5; }

        // Pack 80-bit entropy (10 bytes) into 16 Base32 chars (5 bits each)
        int bitBuf = 0, bits = 0, outIdx = 10;
        for (int i = 0; i < 10 && outIdx < 26; i++)
        {
            bitBuf = (bitBuf << 8) | entropy10[i];
            bits += 8;
            while (bits >= 5 && outIdx < 26)
            {
                bits -= 5;
                chars[outIdx++] = Alphabet[(bitBuf >> bits) & 31];
            }
        }
        return $"{prefix}_{new string(chars)}";
    }
}
