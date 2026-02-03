namespace MeterManagement.Core.Entities;

/// <summary>
/// Stores cryptographic keys for a meter (encrypted at rest)
/// </summary>
public class MeterKey
{
    public int Id { get; set; }

    /// <summary>
    /// Foreign key to the meter
    /// </summary>
    public int MeterId { get; set; }

    /// <summary>
    /// Navigation property for the meter
    /// </summary>
    public virtual Meter? Meter { get; set; }

    /// <summary>
    /// Encrypted AES-128 key for token payload encryption
    /// Encrypted using the master key
    /// </summary>
    public byte[] EncryptedAesKey { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Encrypted HMAC-SHA256 key for token integrity
    /// Encrypted using the master key
    /// </summary>
    public byte[] EncryptedHmacKey { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Key version for key rotation support
    /// </summary>
    public int KeyVersion { get; set; } = 1;

    /// <summary>
    /// When the key was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the key expires (null = no expiration)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Whether this key is currently active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Hash of the meter number for quick lookup
    /// Used in token validation without exposing full meter number
    /// </summary>
    public byte[] MeterIdHash { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Simulator master key (Base64) - stored for syncing with meter simulator
    /// </summary>
    /// <summary>
    /// Root key associated with this specific meter/device
    /// </summary>
    public string? DeviceRootKey { get; set; }
}
