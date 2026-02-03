using MeterManagement.Core.Enums;

namespace MeterManagement.Firmware;

/// <summary>
/// Represents the internal state of a prepaid electricity meter
/// This simulates the secure storage and runtime state of actual meter firmware
/// </summary>
public class MeterState
{
    /// <summary>
    /// Unique meter identifier
    /// </summary>
    public string MeterNumber { get; set; } = string.Empty;

    /// <summary>
    /// Hardware serial number
    /// </summary>
    public string SerialNumber { get; set; } = string.Empty;

    /// <summary>
    /// Current kWh balance available for consumption
    /// </summary>
    public decimal Balance { get; set; }

    /// <summary>
    /// Current tariff rate per kWh
    /// </summary>
    public decimal TariffRate { get; set; }

    /// <summary>
    /// Last processed token counter value
    /// Any token with counter <= this value will be rejected
    /// </summary>
    public int LastTokenCounter { get; set; }

    /// <summary>
    /// AES-128 key for token decryption (in real hardware, this is in secure element)
    /// </summary>
    public byte[] AesKey { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// HMAC key for token verification
    /// </summary>
    public byte[] HmacKey { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Pre-computed hash of meter ID for token binding verification
    /// </summary>
    public byte[] MeterIdHash { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Master key used to derive AES/HMAC keys (stored for web sync)
    /// </summary>
    public byte[] MasterKey { get; set; } = Array.Empty<byte>();

    /// <summary>
    /// Whether the meter has detected tampering
    /// </summary>
    public bool IsTampered { get; set; }

    /// <summary>
    /// Meter operational status
    /// </summary>
    public MeterStatus Status { get; set; } = MeterStatus.Active;

    /// <summary>
    /// Low balance warning threshold in kWh
    /// </summary>
    public decimal LowBalanceThreshold { get; set; } = 10m;

    /// <summary>
    /// Key version for multi-key support
    /// </summary>
    public int KeyVersion { get; set; } = 1;

    /// <summary>
    /// Path to persistent state file (for simulator)
    /// </summary>
    public string? StateFilePath { get; set; }

    /// <summary>
    /// Total kWh consumed since installation
    /// </summary>
    public decimal TotalConsumed { get; set; }

    /// <summary>
    /// Timestamp of last token application
    /// </summary>
    public DateTime? LastTokenTime { get; set; }

    /// <summary>
    /// Check if balance is below warning threshold
    /// </summary>
    public bool IsLowBalance => Balance < LowBalanceThreshold;

    /// <summary>
    /// Check if meter is ready to accept tokens
    /// </summary>
    public bool CanAcceptTokens => Status == MeterStatus.Active || 
                                    (Status == MeterStatus.Tampered && !IsTampered);

    // ========== Emergency Credit Properties ==========

    /// <summary>
    /// Whether emergency credit feature is enabled for this meter
    /// </summary>
    public bool EmergencyCreditEnabled { get; set; } = true;

    /// <summary>
    /// Fixed amount of kWh provided when emergency credit is activated
    /// </summary>
    public decimal EmergencyCreditLimit { get; set; } = 10m;

    /// <summary>
    /// Current emergency credit debt to be repaid
    /// </summary>
    public decimal EmergencyCreditDebt { get; set; }

    /// <summary>
    /// Check if emergency credit is available to be activated
    /// </summary>
    public bool IsEmergencyCreditAvailable => 
        EmergencyCreditEnabled && 
        EmergencyCreditDebt == 0 && 
        Balance < LowBalanceThreshold;
}
