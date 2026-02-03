using MeterManagement.Core.DTOs;
using MeterManagement.Core.Entities;
using MeterManagement.Core.Enums;
using MeterManagement.Core.Interfaces;
using MeterManagement.Crypto;
using MeterManagement.Data;
using MeterManagement.Data.Repositories;
using Microsoft.Extensions.Configuration;
using System.Text;

namespace MeterManagement.Services;

/// <summary>
/// Service for generating prepaid tokens
/// </summary>
public class TokenVendingService : ITokenService
{
    private readonly TokenRepository _tokenRepo;
    private readonly MeterRepository _meterRepo;
    private readonly IKeyManagementService _keyService;
    private readonly AuditLogRepository _auditRepo;
    private readonly ApplicationDbContext _context;

    public TokenVendingService(
        TokenRepository tokenRepo,
        MeterRepository meterRepo,
        IKeyManagementService keyService,
        AuditLogRepository auditRepo,
        ApplicationDbContext context)
    {
        _tokenRepo = tokenRepo;
        _meterRepo = meterRepo;
        _keyService = keyService;
        _auditRepo = auditRepo;
        _context = context;
    }

    public async Task<TokenGenerationResponse> GenerateTokenAsync(TokenGenerationRequest request)
    {
        try
        {
            // Get meter
            var meter = await _meterRepo.GetByIdAsync(request.MeterId);
            if (meter == null)
            {
                return TokenGenerationResponse.Failure("Meter not found");
            }

            if (meter.Status == MeterStatus.Decommissioned)
            {
                return TokenGenerationResponse.Failure("Meter has been decommissioned");
            }

            // Get meter keys
            var keys = await _keyService.GetMeterKeysAsync(request.MeterId);
            if (keys == null)
            {
                return TokenGenerationResponse.Failure("Meter keys not found");
            }

            // Increment token counter
            meter.TokenCounter++;
            var tokenCounter = meter.TokenCounter;

            // Build payload based on token type
            byte[] payload = request.TokenType switch
            {
                TokenType.Credit => PayloadBuilder.BuildCreditPayload(request.Amount, keys.MeterIdHash),
                TokenType.Tariff => PayloadBuilder.BuildTariffPayload(request.Amount, keys.MeterIdHash),
                _ => PayloadBuilder.BuildCreditPayload(request.Amount, keys.MeterIdHash)
            };

            // Encrypt payload using compact encryption (preserves size)
            var encrypted = CompactEncryption.Encrypt(
                payload, 
                keys.AesKey, 
                tokenCounter, 
                keys.MeterIdHash);

            // Generate token string (without HMAC)
            var tokenType = ((int)request.TokenType).ToString("D2");
            var counterStr = (tokenCounter % 100).ToString("D2");
            var payloadStr = EncodePayloadToDigits(encrypted);
            var tokenWithoutHmac = $"{tokenType}{counterStr}{payloadStr}";

            // Generate HMAC
            var hmacInput = Encoding.ASCII.GetBytes(tokenWithoutHmac);
            var hmac = HmacGenerator.ComputeTruncatedHmac(hmacInput, keys.HmacKey, 2);
            var hmacStr = (((hmac[0] << 8) | hmac[1]) % 10000).ToString("D4");

            var tokenValue = $"{tokenWithoutHmac}{hmacStr}";

            // Ensure exactly 20 digits
            if (tokenValue.Length != 20)
            {
                // Pad or truncate as needed
                tokenValue = tokenValue.PadRight(20, '0')[..20];
            }

            // Save token record
            var token = new Token
            {
                MeterId = request.MeterId,
                TokenValue = tokenValue,
                TokenType = request.TokenType,
                Amount = request.Amount,
                TokenCounter = tokenCounter,
                GeneratedById = request.GeneratedById,
                Reference = request.Reference,
                PaymentAmount = request.PaymentAmount
            };

            await _tokenRepo.CreateAsync(token);

            // Update meter
            meter.LastTokenDate = DateTime.UtcNow;
            await _meterRepo.UpdateAsync(meter);

            // Audit log
            await _auditRepo.CreateAsync(new AuditLog
            {
                UserId = request.GeneratedById,
                Action = "TokenGenerated",
                EntityType = "Token",
                EntityId = token.Id,
                NewValues = $"{{\"meterNumber\":\"{meter.MeterNumber}\",\"type\":\"{request.TokenType}\",\"amount\":{request.Amount}}}"
            });

            return TokenGenerationResponse.Success(tokenValue, token.Id);
        }
        catch (Exception ex)
        {
            return TokenGenerationResponse.Failure($"Token generation failed: {ex.Message}");
        }
    }

    public async Task<IEnumerable<Token>> GetTokenHistoryAsync(int meterId, int count = 50)
    {
        return await _tokenRepo.GetByMeterIdAsync(meterId, count);
    }

    public async Task<Token?> GetTokenByValueAsync(string tokenValue)
    {
        return await _tokenRepo.GetByValueAsync(tokenValue);
    }

    public async Task<bool> MarkTokenUsedAsync(string tokenValue)
    {
        return await _tokenRepo.MarkAsUsedAsync(tokenValue);
    }

    /// <summary>
    /// Encode encrypted bytes to 12 decimal digits
    /// </summary>
    private string EncodePayloadToDigits(byte[] encrypted)
    {
        // Take first 5 bytes (40 bits) and convert to decimal
        var bytes = encrypted.Take(5).ToArray();
        var padded = new byte[bytes.Length + 1];
        Array.Copy(bytes, 0, padded, 0, bytes.Length);
        padded[^1] = 0; // Ensure positive
        
        var bigInt = new System.Numerics.BigInteger(padded);
        var result = bigInt.ToString();
        
        if (result.Length > 12)
            result = result[..12];
        else
            result = result.PadLeft(12, '0');
            
        return result;
    }
}
