using System.Security.Cryptography;

namespace MeterManagement.Crypto;

/// <summary>
/// AES-128-CBC encryption and decryption for token payloads
/// </summary>
public static class TokenEncryption
{
    private const int KeySize = 16; // 128 bits
    private const int IvSize = 16;  // 128 bits

    /// <summary>
    /// Encrypt a payload using AES-128-CBC
    /// </summary>
    /// <param name="payload">Plaintext payload (8 bytes)</param>
    /// <param name="key">AES key (16 bytes)</param>
    /// <returns>Encrypted data with IV prepended</returns>
    public static byte[] Encrypt(byte[] payload, byte[] key)
    {
        if (key.Length != KeySize)
            throw new ArgumentException($"Key must be {KeySize} bytes", nameof(key));

        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var encrypted = encryptor.TransformFinalBlock(payload, 0, payload.Length);

        // Prepend IV to encrypted data
        var result = new byte[IvSize + encrypted.Length];
        Array.Copy(aes.IV, 0, result, 0, IvSize);
        Array.Copy(encrypted, 0, result, IvSize, encrypted.Length);

        return result;
    }

    /// <summary>
    /// Encrypt with a deterministic IV derived from token counter
    /// This allows smaller token size by not transmitting IV
    /// </summary>
    public static byte[] EncryptWithDerivedIv(byte[] payload, byte[] key, int tokenCounter, byte[] meterIdHash)
    {
        if (key.Length != KeySize)
            throw new ArgumentException($"Key must be {KeySize} bytes", nameof(key));

        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        // Derive IV from token counter and meter ID hash
        aes.IV = DeriveIv(tokenCounter, meterIdHash);

        using var encryptor = aes.CreateEncryptor();
        return encryptor.TransformFinalBlock(payload, 0, payload.Length);
    }

    /// <summary>
    /// Decrypt data encrypted with derived IV
    /// </summary>
    public static byte[] DecryptWithDerivedIv(byte[] encryptedData, byte[] key, int tokenCounter, byte[] meterIdHash)
    {
        if (key.Length != KeySize)
            throw new ArgumentException($"Key must be {KeySize} bytes", nameof(key));

        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.IV = DeriveIv(tokenCounter, meterIdHash);

        using var decryptor = aes.CreateDecryptor();
        return decryptor.TransformFinalBlock(encryptedData, 0, encryptedData.Length);
    }

    /// <summary>
    /// Derive a deterministic IV from counter and meter hash
    /// </summary>
    private static byte[] DeriveIv(int tokenCounter, byte[] meterIdHash)
    {
        var ivData = new byte[IvSize];
        
        // First 4 bytes: token counter (big endian)
        ivData[0] = (byte)((tokenCounter >> 24) & 0xFF);
        ivData[1] = (byte)((tokenCounter >> 16) & 0xFF);
        ivData[2] = (byte)((tokenCounter >> 8) & 0xFF);
        ivData[3] = (byte)(tokenCounter & 0xFF);

        // Next bytes: meter ID hash (truncated/padded to fill)
        var hashBytes = Math.Min(meterIdHash.Length, IvSize - 4);
        Array.Copy(meterIdHash, 0, ivData, 4, hashBytes);

        return ivData;
    }

    /// <summary>
    /// Decrypt data with prepended IV
    /// </summary>
    public static byte[] Decrypt(byte[] encryptedWithIv, byte[] key)
    {
        if (key.Length != KeySize)
            throw new ArgumentException($"Key must be {KeySize} bytes", nameof(key));
        if (encryptedWithIv.Length < IvSize)
            throw new ArgumentException("Encrypted data too short", nameof(encryptedWithIv));

        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        // Extract IV
        aes.IV = encryptedWithIv.Take(IvSize).ToArray();
        var encrypted = encryptedWithIv.Skip(IvSize).ToArray();

        using var decryptor = aes.CreateDecryptor();
        return decryptor.TransformFinalBlock(encrypted, 0, encrypted.Length);
    }
}
