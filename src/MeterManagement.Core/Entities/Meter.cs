using MeterManagement.Core.Enums;

namespace MeterManagement.Core.Entities;

/// <summary>
/// Represents a prepaid electricity meter in the system
/// </summary>
public class Meter
{
    public int Id { get; set; }

    /// <summary>
    /// Unique meter number (e.g., "37123456789")
    /// </summary>
    public string MeterNumber { get; set; } = string.Empty;

    /// <summary>
    /// Hardware serial number
    /// </summary>
    public string SerialNumber { get; set; } = string.Empty;

    /// <summary>
    /// Current operational status
    /// </summary>
    public MeterStatus Status { get; set; } = MeterStatus.Pending;

    /// <summary>
    /// Current kWh balance available for consumption
    /// </summary>
    public decimal CurrentBalance { get; set; }

    /// <summary>
    /// Monotonic counter for anti-replay protection
    /// Incremented with each token processed
    /// </summary>
    public int TokenCounter { get; set; }

    /// <summary>
    /// Foreign key to the currently active tariff
    /// </summary>
    public int CurrentTariffId { get; set; }

    /// <summary>
    /// Navigation property for current tariff
    /// </summary>
    public virtual Tariff? CurrentTariff { get; set; }

    /// <summary>
    /// Date when the meter was installed
    /// </summary>
    public DateTime InstalledDate { get; set; }

    /// <summary>
    /// Date of the last token applied to this meter
    /// </summary>
    public DateTime? LastTokenDate { get; set; }

    /// <summary>
    /// Physical location/address of the meter
    /// </summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>
    /// Customer name associated with this meter
    /// </summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>
    /// Customer phone number for notifications
    /// </summary>
    public string CustomerPhone { get; set; } = string.Empty;

    /// <summary>
    /// Whether the meter has detected tampering
    /// </summary>
    public bool IsTampered { get; set; }

    /// <summary>
    /// Date when the meter was registered in the system
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Last update timestamp
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Navigation property for meter keys
    /// </summary>
    public virtual MeterKey? MeterKey { get; set; }

    /// <summary>
    /// Navigation property for tokens applied to this meter
    /// </summary>
    public virtual ICollection<Token> Tokens { get; set; } = new List<Token>();
}
