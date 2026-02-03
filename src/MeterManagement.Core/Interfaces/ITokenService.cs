using MeterManagement.Core.DTOs;
using MeterManagement.Core.Entities;

namespace MeterManagement.Core.Interfaces;

/// <summary>
/// Service for generating and managing tokens
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Generate a new token for a meter
    /// </summary>
    Task<TokenGenerationResponse> GenerateTokenAsync(TokenGenerationRequest request);

    /// <summary>
    /// Get token history for a meter
    /// </summary>
    Task<IEnumerable<Token>> GetTokenHistoryAsync(int meterId, int count = 50);

    /// <summary>
    /// Get a token by its value
    /// </summary>
    Task<Token?> GetTokenByValueAsync(string tokenValue);

    /// <summary>
    /// Mark a token as used (called by meter simulator for sync)
    /// </summary>
    Task<bool> MarkTokenUsedAsync(string tokenValue);
}
