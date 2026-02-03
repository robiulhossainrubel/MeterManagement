namespace MeterManagement.Core.Enums;

/// <summary>
/// Represents the operational status of a meter
/// </summary>
public enum MeterStatus
{
    /// <summary>
    /// Meter is registered but not yet activated
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Meter is active and operational
    /// </summary>
    Active = 1,

    /// <summary>
    /// Meter is temporarily suspended
    /// </summary>
    Suspended = 2,

    /// <summary>
    /// Meter has been decommissioned
    /// </summary>
    Decommissioned = 3,

    /// <summary>
    /// Meter has been flagged due to tamper detection
    /// </summary>
    Tampered = 4
}
