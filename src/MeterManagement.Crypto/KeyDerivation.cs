using System.Security.Cryptography;
using System.Text;

namespace MeterManagement.Crypto;

/// <summary>
/// Key derivation using HKDF (HMAC-based Key Derivation Function)
/// </summary>
public static class KeyDerivation
{
    private const int AesKeySize = 16;  // 128 bits
    private const int HmacKeySize = 32; // 256 bits

    /// <summary>
    /// Derive meter-specific keys from master key
    /// </summary>
    /// <param name="masterKey">Master key (should be stored securely)</param>
    /// <param name="meterNumber">Unique meter identifier</param>
    /// <returns>Tuple of (AES key, HMAC key)</returns>
    public static (byte[] AesKey, byte[] HmacKey) DeriveKeysForMeter(byte[] masterKey, string meterNumber)
    {
        var salt = Encoding.UTF8.GetBytes($"PrepaidMeter_{meterNumber}");
        var info = Encoding.UTF8.GetBytes("MeterManagement_v1");

        // Derive enough key material for both keys
        var derivedMaterial = Hkdf(masterKey, salt, info, AesKeySize + HmacKeySize);

        var aesKey = derivedMaterial.Take(AesKeySize).ToArray();
        var hmacKey = derivedMaterial.Skip(AesKeySize).Take(HmacKeySize).ToArray();

        return (aesKey, hmacKey);
    }

    /// <summary>
    /// Compute a hash of the meter ID for embedding in tokens
    /// </summary>
    public static byte[] ComputeMeterIdHash(string meterNumber)
    {
        var input = Encoding.UTF8.GetBytes($"MeterId_{meterNumber}");
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(input);
        // Take first 3 bytes (24 bits) for token embedding
        return hash.Take(3).ToArray();
    }

    /// <summary>
    /// Generate a new random master key
    /// </summary>
    public static byte[] GenerateMasterKey(int sizeBytes = 32)
    {
        return RandomNumberGenerator.GetBytes(sizeBytes);
    }

    /// <summary>
    /// Generate random key material
    /// </summary>
    public static byte[] GenerateRandomKey(int sizeBytes)
    {
        return RandomNumberGenerator.GetBytes(sizeBytes);
    }

    /// <summary>
    /// HKDF (HMAC-based Key Derivation Function) implementation
    /// RFC 5869
    /// </summary>
    private static byte[] Hkdf(byte[] ikm, byte[] salt, byte[] info, int outputLength)
    {
        // HKDF-Extract
        using var extractHmac = new HMACSHA256(salt.Length > 0 ? salt : new byte[32]);
        var prk = extractHmac.ComputeHash(ikm);

        // HKDF-Expand
        var output = new byte[outputLength];
        var hashLength = 32; // SHA256
        var n = (int)Math.Ceiling((double)outputLength / hashLength);
        var t = Array.Empty<byte>();
        var offset = 0;

        for (int i = 1; i <= n; i++)
        {
            using var expandHmac = new HMACSHA256(prk);
            var input = new byte[t.Length + info.Length + 1];
            Array.Copy(t, 0, input, 0, t.Length);
            Array.Copy(info, 0, input, t.Length, info.Length);
            input[^1] = (byte)i;

            t = expandHmac.ComputeHash(input);
            var toCopy = Math.Min(t.Length, outputLength - offset);
            Array.Copy(t, 0, output, offset, toCopy);
            offset += toCopy;
        }

        return output;
    }

    /// <summary>
    /// Encrypt key material using master key for storage
    /// </summary>
    public static byte[] EncryptForStorage(byte[] keyMaterial, byte[] masterKey)
    {
        return TokenEncryption.Encrypt(keyMaterial, masterKey.Take(16).ToArray());
    }

    /// <summary>
    /// Decrypt key material from storage
    /// </summary>
    public static byte[] DecryptFromStorage(byte[] encryptedKey, byte[] masterKey)
    {
        return TokenEncryption.Decrypt(encryptedKey, masterKey.Take(16).ToArray());
    }
}
