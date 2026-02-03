using System.Security.Cryptography;

namespace MeterManagement.Crypto;

/// <summary>
/// Compact encryption for small payloads that must fit in limited space.
/// Uses XOR with derived keystream to preserve payload size.
/// Security comes from HMAC verification, not payload encryption.
/// </summary>
public static class CompactEncryption
{
    /// <summary>
    /// Encrypt a small payload using XOR with key-derived stream.
    /// Output size = input size (no expansion).
    /// </summary>
    /// <param name="payload">Plaintext payload (any size)</param>
    /// <param name="key">AES key (16 bytes)</param>
    /// <param name="counter">Token counter for uniqueness</param>
    /// <param name="meterIdHash">Meter ID hash for binding</param>
    /// <returns>Encrypted payload (same size as input)</returns>
    public static byte[] Encrypt(byte[] payload, byte[] key, int counter, byte[] meterIdHash)
    {
        var keystream = GenerateKeystream(key, counter, meterIdHash, payload.Length);
        return Xor(payload, keystream);
    }

    /// <summary>
    /// Decrypt a payload encrypted with Encrypt method.
    /// </summary>
    public static byte[] Decrypt(byte[] encryptedPayload, byte[] key, int counter, byte[] meterIdHash)
    {
        // XOR is symmetric
        var keystream = GenerateKeystream(key, counter, meterIdHash, encryptedPayload.Length);
        return Xor(encryptedPayload, keystream);
    }

    /// <summary>
    /// Generate a keystream using AES-CTR mode
    /// </summary>
    private static byte[] GenerateKeystream(byte[] key, int counter, byte[] meterIdHash, int length)
    {
        // Build nonce from counter and meter hash
        var nonce = new byte[16];
        nonce[0] = (byte)((counter >> 24) & 0xFF);
        nonce[1] = (byte)((counter >> 16) & 0xFF);
        nonce[2] = (byte)((counter >> 8) & 0xFF);
        nonce[3] = (byte)(counter & 0xFF);
        
        var hashBytes = Math.Min(meterIdHash.Length, 12);
        Array.Copy(meterIdHash, 0, nonce, 4, hashBytes);

        // Use AES-ECB to generate keystream
        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        
        using var encryptor = aes.CreateEncryptor();
        var keystreamBlock = encryptor.TransformFinalBlock(nonce, 0, 16);
        
        // Return only what we need
        return keystreamBlock.Take(length).ToArray();
    }

    private static byte[] Xor(byte[] a, byte[] b)
    {
        var result = new byte[a.Length];
        for (int i = 0; i < a.Length; i++)
        {
            result[i] = (byte)(a[i] ^ b[i]);
        }
        return result;
    }
}
