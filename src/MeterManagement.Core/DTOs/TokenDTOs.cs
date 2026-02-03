using MeterManagement.Core.Enums;

namespace MeterManagement.Core.DTOs;

/// <summary>
/// Result of token validation on meter side
/// </summary>
public class TokenValidationResult
{
    public TokenResult Result { get; set; }
    public TokenType? TokenType { get; set; }
    public decimal? Amount { get; set; }
    public int? TokenCounter { get; set; }
    public string? ErrorMessage { get; set; }

    public bool IsSuccess => Result == TokenResult.Success;

    public static TokenValidationResult Success(TokenType tokenType, decimal amount, int counter) => new()
    {
        Result = TokenResult.Success,
        TokenType = tokenType,
        Amount = amount,
        TokenCounter = counter
    };

    public static TokenValidationResult Failure(TokenResult result, string message) => new()
    {
        Result = result,
        ErrorMessage = message
    };
}

/// <summary>
/// Request for token generation
/// </summary>
public class TokenGenerationRequest
{
    public int MeterId { get; set; }
    public TokenType TokenType { get; set; }
    public decimal Amount { get; set; }
    public int GeneratedById { get; set; }
    public string? Reference { get; set; }
    public decimal? PaymentAmount { get; set; }
}

/// <summary>
/// Response from token generation
/// </summary>
public class TokenGenerationResponse
{
    public bool IsSuccess { get; set; }
    public string? Token { get; set; }
    public string? FormattedToken { get; set; }
    public int? TokenId { get; set; }
    public string? ErrorMessage { get; set; }

    public static TokenGenerationResponse Success(string token, int tokenId) => new()
    {
        IsSuccess = true,
        Token = token,
        FormattedToken = FormatToken(token),
        TokenId = tokenId
    };

    public static TokenGenerationResponse Failure(string error) => new()
    {
        IsSuccess = false,
        ErrorMessage = error
    };

    private static string FormatToken(string token)
    {
        // Format as XXXX XXXX XXXX XXXX XXXX
        if (token.Length != 20) return token;
        return $"{token[0..4]} {token[4..8]} {token[8..12]} {token[12..16]} {token[16..20]}";
    }
}

/// <summary>
/// Decrypted meter keys for token operations
/// </summary>
public class MeterKeyPair
{
    public byte[] AesKey { get; set; } = Array.Empty<byte>();
    public byte[] HmacKey { get; set; } = Array.Empty<byte>();
    public byte[] MeterIdHash { get; set; } = Array.Empty<byte>();
    public int KeyVersion { get; set; }
}

/// <summary>
/// Token payload before encryption
/// </summary>
public class TokenPayload
{
    public TokenType TokenType { get; set; }
    public int TokenCounter { get; set; }
    public decimal Amount { get; set; }
    public byte[] MeterIdHash { get; set; } = Array.Empty<byte>();
}
