using System.Security.Cryptography;

namespace MeterManagement.Crypto;

/// <summary>
/// HMAC-SHA256 generation for token integrity verification
/// </summary>
public static class HmacGenerator
{
    /// <summary>
    /// Generate HMAC-SHA256 for data
    /// </summary>
    /// <param name="data">Data to authenticate</param>
    /// <param name="key">HMAC key (recommended: 32 bytes)</param>
    /// <returns>Full 32-byte HMAC</returns>
    public static byte[] ComputeHmac(byte[] data, byte[] key)
    {
        using var hmac = new HMACSHA256(key);
        return hmac.ComputeHash(data);
    }

    /// <summary>
    /// Generate truncated HMAC for token (4 bytes / 8 hex digits)
    /// </summary>
    public static byte[] ComputeTruncatedHmac(byte[] data, byte[] key, int truncateToBytes = 4)
    {
        var fullHmac = ComputeHmac(data, key);
        return fullHmac.Take(truncateToBytes).ToArray();
    }

    /// <summary>
    /// Verify HMAC using constant-time comparison
    /// </summary>
    public static bool VerifyHmac(byte[] data, byte[] key, byte[] expectedHmac)
    {
        var computed = ComputeHmac(data, key);
        
        // Take only as many bytes as expected
        var computedTruncated = computed.Take(expectedHmac.Length).ToArray();
        
        return CryptographicEquals(computedTruncated, expectedHmac);
    }

    /// <summary>
    /// Constant-time comparison to prevent timing attacks
    /// </summary>
    public static bool CryptographicEquals(byte[] a, byte[] b)
    {
        if (a.Length != b.Length)
            return false;

        int diff = 0;
        for (int i = 0; i < a.Length; i++)
        {
            diff |= a[i] ^ b[i];
        }
        return diff == 0;
    }
}
