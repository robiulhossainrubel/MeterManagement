using MeterManagement.Core.Enums;
using System.Text;

namespace MeterManagement.Crypto;

/// <summary>
/// Build and parse token payloads
/// 
/// Payload Structure (5 bytes / 40 bits):
/// - Bytes 0-1: Amount encoding (16 bits, supports 0-65535)
/// - Bytes 2-4: Meter ID Hash (24 bits)
///
/// For Credit tokens: Amount = kWh * 10 (supports 0.1 kWh precision up to 6553.5 kWh)
/// For Tariff tokens: Amount = rate * 100 (supports 0.01 precision up to 655.35)
/// </summary>
public static class PayloadBuilder
{
    /// <summary>
    /// Build a credit token payload
    /// </summary>
    public static byte[] BuildCreditPayload(decimal kWh, byte[] meterIdHash)
    {
        // Convert kWh to 16-bit value (0.1 kWh precision)
        var amountEncoded = (ushort)(kWh * 10);
        return BuildPayload(amountEncoded, meterIdHash);
    }

    /// <summary>
    /// Build a tariff token payload
    /// </summary>
    public static byte[] BuildTariffPayload(decimal ratePerKwh, byte[] meterIdHash)
    {
        // Convert rate to 16-bit value (0.01 precision)
        var amountEncoded = (ushort)(ratePerKwh * 100);
        return BuildPayload(amountEncoded, meterIdHash);
    }

    /// <summary>
    /// Build a generic token payload
    /// </summary>
    private static byte[] BuildPayload(ushort amount, byte[] meterIdHash)
    {
        var payload = new byte[5];
        
        // Amount (big endian, 2 bytes)
        payload[0] = (byte)((amount >> 8) & 0xFF);
        payload[1] = (byte)(amount & 0xFF);
        
        // Meter ID Hash (3 bytes)
        if (meterIdHash.Length >= 3)
        {
            payload[2] = meterIdHash[0];
            payload[3] = meterIdHash[1];
            payload[4] = meterIdHash[2];
        }
        
        return payload;
    }

    /// <summary>
    /// Parse a credit token payload
    /// </summary>
    public static (decimal kWh, byte[] meterIdHash) ParseCreditPayload(byte[] payload)
    {
        var (amountRaw, hash) = ParsePayload(payload);
        var kWh = amountRaw / 10m;
        return (kWh, hash);
    }

    /// <summary>
    /// Parse a tariff token payload
    /// </summary>
    public static (decimal rate, byte[] meterIdHash) ParseTariffPayload(byte[] payload)
    {
        var (amountRaw, hash) = ParsePayload(payload);
        var rate = amountRaw / 100m;
        return (rate, hash);
    }

    /// <summary>
    /// Parse a generic payload
    /// </summary>
    private static (ushort amount, byte[] meterIdHash) ParsePayload(byte[] payload)
    {
        if (payload.Length < 5)
            throw new ArgumentException("Payload too short", nameof(payload));

        var amount = (ushort)((payload[0] << 8) | payload[1]);
        var hash = new byte[] { payload[2], payload[3], payload[4] };
        
        return (amount, hash);
    }

    /// <summary>
    /// Build the data to be HMACed (token type + counter + encrypted payload)
    /// </summary>
    public static byte[] BuildHmacInput(TokenType tokenType, int counter, byte[] encryptedPayload)
    {
        var typeBytes = Encoding.ASCII.GetBytes(((int)tokenType).ToString("D2"));
        var counterBytes = Encoding.ASCII.GetBytes((counter % 100).ToString("D2"));
        
        var input = new byte[typeBytes.Length + counterBytes.Length + encryptedPayload.Length];
        Array.Copy(typeBytes, 0, input, 0, typeBytes.Length);
        Array.Copy(counterBytes, 0, input, typeBytes.Length, counterBytes.Length);
        Array.Copy(encryptedPayload, 0, input, typeBytes.Length + counterBytes.Length, encryptedPayload.Length);
        
        return input;
    }
}
