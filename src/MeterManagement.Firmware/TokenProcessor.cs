using MeterManagement.Core.DTOs;
using MeterManagement.Core.Enums;
using MeterManagement.Crypto;

namespace MeterManagement.Firmware;

/// <summary>
/// Token processor - handles validation and application of tokens on the meter side
/// This simulates the firmware logic that would run on actual meter hardware
/// </summary>
public class TokenProcessor
{
    private readonly MeterState _state;

    public TokenProcessor(MeterState state)
    {
        _state = state;
    }

    /// <summary>
    /// Process a 20-digit token and update meter state
    /// </summary>
    public TokenValidationResult ProcessToken(string token)
    {
        try
        {
            // Step 1: Clean and validate format
            token = token.Replace(" ", "").Trim();
            if (token.Length != 20 || !token.All(char.IsDigit))
            {
                return TokenValidationResult.Failure(TokenResult.InvalidFormat, 
                    "Token must be exactly 20 digits");
            }

            // Step 2: Decode token components
            TokenComponents components;
            try
            {
                components = TokenCodec.Decode(token);
            }
            catch (Exception ex)
            {
                return TokenValidationResult.Failure(TokenResult.InvalidFormat, 
                    $"Failed to decode token: {ex.Message}");
            }

            // Step 3: Anti-replay check (using counter mod 100)
            // In real implementation, the full counter would be in encrypted payload
            var tokenCounterFull = EstimateFullCounter(components.Counter);
            if (tokenCounterFull <= _state.LastTokenCounter)
            {
                return TokenValidationResult.Failure(TokenResult.ReplayAttack, 
                    "Token already used or counter too low");
            }

            // Step 4: Verify HMAC before decryption (prevents oracle attacks)
            var hmacInput = System.Text.Encoding.ASCII.GetBytes(components.RawTokenWithoutHmac);
            var expectedHmac = HmacGenerator.ComputeTruncatedHmac(hmacInput, _state.HmacKey, 2);
            
            // Compare encoded HMAC values
            var expectedHmacEncoded = ((expectedHmac[0] << 8) | expectedHmac[1]) % 10000;
            var receivedHmacEncoded = (components.Hmac[0] << 8) | components.Hmac[1];
            
            if (expectedHmacEncoded != receivedHmacEncoded)
            {
                return TokenValidationResult.Failure(TokenResult.InvalidHmac, 
                    "Token integrity check failed");
            }

            // Step 5: Decrypt payload using compact encryption
            byte[] decryptedPayload;
            try
            {
                var encryptedData = components.EncryptedPayload;
                
                decryptedPayload = CompactEncryption.Decrypt(
                    encryptedData, 
                    _state.AesKey, 
                    tokenCounterFull, 
                    _state.MeterIdHash);
            }
            catch (Exception)
            {
                return TokenValidationResult.Failure(TokenResult.DecryptionFailed, 
                    "Failed to decrypt token payload");
            }

            // Step 6: Verify meter binding
            var (amount, payloadMeterHash) = ParsePayload(decryptedPayload, components.TokenType);
            if (!HmacGenerator.CryptographicEquals(payloadMeterHash, _state.MeterIdHash))
            {
                return TokenValidationResult.Failure(TokenResult.WrongMeter, 
                    "Token was generated for a different meter");
            }

            // Step 7: Check if meter can accept this token type
            if (_state.IsTampered && components.TokenType != TokenType.ClearTamper)
            {
                return TokenValidationResult.Failure(TokenResult.MeterTampered, 
                    "Meter is in tampered state. Apply clear tamper token first.");
            }

            // Step 8: Apply token based on type
            switch (components.TokenType)
            {
                case TokenType.Credit:
                    _state.Balance += amount;
                    break;

                case TokenType.Tariff:
                    _state.TariffRate = amount;
                    break;

                case TokenType.ClearTamper:
                    _state.IsTampered = false;
                    _state.Status = MeterStatus.Active;
                    break;

                case TokenType.Configuration:
                    // Configuration tokens could update other settings
                    // For now, just acknowledge
                    break;

                case TokenType.Test:
                    // Test tokens don't modify state, just verify validity
                    break;

                default:
                    return TokenValidationResult.Failure(TokenResult.UnknownTokenType, 
                        $"Unknown token type: {components.TokenType}");
            }

            // Step 9: Update counter (CRITICAL - must persist before returning success)
            _state.LastTokenCounter = tokenCounterFull;
            _state.LastTokenTime = DateTime.UtcNow;

            return TokenValidationResult.Success(components.TokenType, amount, tokenCounterFull);
        }
        catch (Exception ex)
        {
            return TokenValidationResult.Failure(TokenResult.InvalidFormat, 
                $"Unexpected error: {ex.Message}");
        }
    }

    /// <summary>
    /// Estimate full counter value from 2-digit counter in token
    /// Uses the last known counter to determine the correct range
    /// </summary>
    private int EstimateFullCounter(int counterMod100)
    {
        var baseCounter = (_state.LastTokenCounter / 100) * 100;
        var candidate = baseCounter + counterMod100;
        
        // If the candidate is less than or equal to last counter, it must be in next range
        if (candidate <= _state.LastTokenCounter)
        {
            candidate += 100;
        }
        
        return candidate;
    }

    /// <summary>
    /// Parse payload based on token type
    /// </summary>
    private (decimal amount, byte[] meterIdHash) ParsePayload(byte[] payload, TokenType tokenType)
    {
        if (payload.Length < 5)
        {
            // Pad if needed
            var padded = new byte[5];
            Array.Copy(payload, 0, padded, 0, Math.Min(payload.Length, 5));
            payload = padded;
        }

        return tokenType switch
        {
            TokenType.Credit => PayloadBuilder.ParseCreditPayload(payload),
            TokenType.Tariff => PayloadBuilder.ParseTariffPayload(payload),
            _ => PayloadBuilder.ParseCreditPayload(payload) // Default parsing
        };
    }
}
