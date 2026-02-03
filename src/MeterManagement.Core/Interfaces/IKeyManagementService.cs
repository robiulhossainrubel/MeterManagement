using MeterManagement.Core.DTOs;

namespace MeterManagement.Core.Interfaces;

/// <summary>
/// Service for cryptographic key management
/// </summary>
public interface IKeyManagementService
{
    /// <summary>
    /// Generate new keys for a meter
    /// </summary>
    /// <param name="meterId">Meter database ID</param>
    /// <param name="meterNumber">Meter number</param>
    /// <param name="deviceRootKey">Optional Base64 root key from device</param>
    Task<MeterKeyPair> GenerateKeysForMeterAsync(int meterId, string meterNumber, string? deviceRootKey = null);

    /// <summary>
    /// Get decrypted keys for a meter
    /// </summary>
    Task<MeterKeyPair?> GetMeterKeysAsync(int meterId);

    /// <summary>
    /// Rotate keys for a meter (generates new keys)
    /// </summary>
    Task<MeterKeyPair> RotateKeysAsync(int meterId);

    /// <summary>
    /// Compute a hash of the meter ID for embedding in tokens
    /// </summary>
    byte[] ComputeMeterIdHash(string meterNumber);
}
