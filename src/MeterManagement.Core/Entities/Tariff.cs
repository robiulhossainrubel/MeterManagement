using MeterManagement.Core.Enums;

namespace MeterManagement.Core.Entities;

/// <summary>
/// Represents a tariff configuration
/// </summary>
public class Tariff
{
    public int Id { get; set; }

    /// <summary>
    /// Tariff name (e.g., "Residential Standard", "Commercial Peak")
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Rate per kilowatt-hour
    /// </summary>
    public decimal RatePerKwh { get; set; }

    /// <summary>
    /// Classification of the tariff
    /// </summary>
    public TariffClass TariffClass { get; set; }

    /// <summary>
    /// Date from which this tariff is effective
    /// </summary>
    public DateTime EffectiveFrom { get; set; }

    /// <summary>
    /// Date until which this tariff is effective (null = indefinite)
    /// </summary>
    public DateTime? EffectiveTo { get; set; }

    /// <summary>
    /// Whether this tariff is currently active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Description of the tariff
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Minimum balance threshold for low balance warning (kWh)
    /// </summary>
    public decimal LowBalanceThreshold { get; set; } = 10m;

    /// <summary>
    /// When the tariff was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Navigation property for meters using this tariff
    /// </summary>
    public virtual ICollection<Meter> Meters { get; set; } = new List<Meter>();
}
