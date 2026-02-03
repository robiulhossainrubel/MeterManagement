using MeterManagement.Core.Enums;
using System.Numerics;

namespace MeterManagement.Crypto;

/// <summary>
/// Encode/decode tokens between binary and 20-digit human-readable format
/// 
/// Token Format (20 digits):
/// TTCC XXXX XXXX XXXX HHHH
/// TT   = Token type (2 digits: 00-99)
/// CC   = Counter encoding (2 digits)
/// XXXX XXXX XXXX = Encrypted payload (12 digits)
/// HHHH = HMAC checksum (4 digits)
/// </summary>
public static class TokenCodec
{
    private const int TotalDigits = 20;
    private const int TypeDigits = 2;
    private const int CounterDigits = 2;
    private const int PayloadDigits = 12;
    private const int HmacDigits = 4;

    /// <summary>
    /// Encode a complete token from components
    /// </summary>
    public static string Encode(TokenType tokenType, int counter, byte[] encryptedPayload, byte[] hmac)
    {
        var typeStr = ((int)tokenType).ToString("D2");
        var counterStr = EncodeCounter(counter);
        var payloadStr = EncodePayload(encryptedPayload);
        var hmacStr = EncodeHmac(hmac);

        var token = $"{typeStr}{counterStr}{payloadStr}{hmacStr}";
        
        if (token.Length != TotalDigits)
            throw new InvalidOperationException($"Token encoding error: expected {TotalDigits} digits, got {token.Length}");

        return token;
    }

    /// <summary>
    /// Decode a token string into components
    /// </summary>
    public static TokenComponents Decode(string token)
    {
        // Remove spaces and validate length
        token = token.Replace(" ", "").Trim();
        
        if (token.Length != TotalDigits)
            throw new ArgumentException($"Token must be {TotalDigits} digits", nameof(token));

        if (!token.All(char.IsDigit))
            throw new ArgumentException("Token must contain only digits", nameof(token));

        return new TokenComponents
        {
            TokenType = (TokenType)int.Parse(token[..TypeDigits]),
            Counter = DecodeCounter(token.Substring(TypeDigits, CounterDigits)),
            EncryptedPayload = DecodePayload(token.Substring(TypeDigits + CounterDigits, PayloadDigits)),
            Hmac = DecodeHmac(token.Substring(TypeDigits + CounterDigits + PayloadDigits, HmacDigits)),
            RawTokenWithoutHmac = token[..^HmacDigits]
        };
    }

    /// <summary>
    /// Format token with spaces for human readability
    /// </summary>
    public static string Format(string token)
    {
        token = token.Replace(" ", "");
        if (token.Length != TotalDigits) return token;
        return $"{token[0..4]} {token[4..8]} {token[8..12]} {token[12..16]} {token[16..20]}";
    }

    /// <summary>
    /// Encode counter (0-65535) to 2 digits using base-100 encoding modulo
    /// </summary>
    private static string EncodeCounter(int counter)
    {
        // Use modulo to fit in 2 digits (00-99)
        // Actual counter is stored in payload for full range
        return (counter % 100).ToString("D2");
    }

    /// <summary>
    /// Decode counter from 2 digits
    /// </summary>
    private static int DecodeCounter(string counterStr)
    {
        return int.Parse(counterStr);
    }

    /// <summary>
    /// Encode binary payload to 12 decimal digits
    /// Uses big integer conversion
    /// </summary>
    private static string EncodePayload(byte[] payload)
    {
        // We need to fit encrypted data into 12 decimal digits
        // 12 decimal digits can represent up to 10^12 - 1 = 999,999,999,999
        // This is approximately 40 bits of data
        // 
        // Our payload is typically 16 bytes (AES block), but the actual
        // meaningful data is smaller. We'll take truncated portion.
        
        if (payload.Length > 5)
            payload = payload.Take(5).ToArray(); // 40 bits max

        // Convert to big integer (positive)
        var paddedPayload = new byte[payload.Length + 1];
        Array.Copy(payload, 0, paddedPayload, 0, payload.Length);
        paddedPayload[^1] = 0; // Ensure positive
        
        var bigInt = new BigInteger(paddedPayload);
        var result = bigInt.ToString();
        
        // Pad or truncate to exactly 12 digits
        if (result.Length > PayloadDigits)
            result = result[..PayloadDigits];
        else
            result = result.PadLeft(PayloadDigits, '0');
            
        return result;
    }

    /// <summary>
    /// Decode 12 decimal digits back to binary
    /// </summary>
    private static byte[] DecodePayload(string payloadStr)
    {
        var bigInt = BigInteger.Parse(payloadStr);
        var bytes = bigInt.ToByteArray();
        
        // Remove sign byte if present and take up to 5 bytes
        if (bytes.Length > 0 && bytes[^1] == 0)
            bytes = bytes[..^1];
            
        // Pad to 5 bytes
        if (bytes.Length < 5)
        {
            var padded = new byte[5];
            Array.Copy(bytes, 0, padded, 0, bytes.Length);
            bytes = padded;
        }
        
        return bytes.Take(5).ToArray();
    }

    /// <summary>
    /// Encode HMAC bytes to 4 decimal digits
    /// </summary>
    private static string EncodeHmac(byte[] hmac)
    {
        // Take first 2 bytes, convert to number, mod 10000
        if (hmac.Length < 2)
            throw new ArgumentException("HMAC too short", nameof(hmac));
            
        var value = (hmac[0] << 8) | hmac[1];
        return (value % 10000).ToString("D4");
    }

    /// <summary>
    /// Decode 4 decimal digits back to comparison bytes
    /// </summary>
    private static byte[] DecodeHmac(string hmacStr)
    {
        var value = int.Parse(hmacStr);
        return new byte[]
        {
            (byte)((value >> 8) & 0xFF),
            (byte)(value & 0xFF)
        };
    }
}

/// <summary>
/// Decoded token components
/// </summary>
public class TokenComponents
{
    public TokenType TokenType { get; set; }
    public int Counter { get; set; }
    public byte[] EncryptedPayload { get; set; } = Array.Empty<byte>();
    public byte[] Hmac { get; set; } = Array.Empty<byte>();
    public string RawTokenWithoutHmac { get; set; } = string.Empty;
}
