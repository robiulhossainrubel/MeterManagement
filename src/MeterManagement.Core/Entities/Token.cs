using MeterManagement.Core.Enums;

namespace MeterManagement.Core.Entities;

/// <summary>
/// Represents a token generated for a meter
/// </summary>
public class Token
{
    public int Id { get; set; }

    /// <summary>
    /// Foreign key to the target meter
    /// </summary>
    public int MeterId { get; set; }

    /// <summary>
    /// Navigation property for the meter
    /// </summary>
    public virtual Meter? Meter { get; set; }

    /// <summary>
    /// The 20-digit token value (without spaces)
    /// </summary>
    public string TokenValue { get; set; } = string.Empty;

    /// <summary>
    /// Type of the token
    /// </summary>
    public TokenType TokenType { get; set; }

    /// <summary>
    /// Amount of kWh for credit tokens, or rate for tariff tokens
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Token counter value at time of generation
    /// </summary>
    public int TokenCounter { get; set; }

    /// <summary>
    /// When the token was generated
    /// </summary>
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the token was used (null if not yet used)
    /// </summary>
    public DateTime? UsedAt { get; set; }

    /// <summary>
    /// User ID who generated the token
    /// </summary>
    public int GeneratedById { get; set; }

    /// <summary>
    /// Navigation property for the operator
    /// </summary>
    public virtual User? GeneratedBy { get; set; }

    /// <summary>
    /// Whether the token has been consumed
    /// </summary>
    public bool IsUsed { get; set; }

    /// <summary>
    /// Additional reference (e.g., payment reference, receipt number)
    /// </summary>
    public string? Reference { get; set; }

    /// <summary>
    /// Customer payment amount (for credit tokens)
    /// </summary>
    public decimal? PaymentAmount { get; set; }
}
