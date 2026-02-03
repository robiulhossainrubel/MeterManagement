namespace MeterManagement.Core.Entities;

/// <summary>
/// Audit log for tracking all system activities
/// </summary>
public class AuditLog
{
    public int Id { get; set; }

    /// <summary>
    /// User who performed the action
    /// </summary>
    public int? UserId { get; set; }

    /// <summary>
    /// Navigation property for the user
    /// </summary>
    public virtual User? User { get; set; }

    /// <summary>
    /// Action performed (e.g., "TokenGenerated", "MeterRegistered")
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// Type of entity affected (e.g., "Meter", "Token")
    /// </summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// ID of the affected entity
    /// </summary>
    public int? EntityId { get; set; }

    /// <summary>
    /// JSON representation of old values (for updates)
    /// </summary>
    public string? OldValues { get; set; }

    /// <summary>
    /// JSON representation of new values
    /// </summary>
    public string? NewValues { get; set; }

    /// <summary>
    /// When the action occurred
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// IP address of the client
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// Additional details or notes
    /// </summary>
    public string? Details { get; set; }
}
