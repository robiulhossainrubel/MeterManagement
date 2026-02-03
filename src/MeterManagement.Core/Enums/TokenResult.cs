namespace MeterManagement.Core.Enums;

/// <summary>
/// Result of token processing on the meter
/// </summary>
public enum TokenResult
{
    /// <summary>
    /// Token processed successfully
    /// </summary>
    Success = 0,

    /// <summary>
    /// Token format is invalid
    /// </summary>
    InvalidFormat = 1,

    /// <summary>
    /// Token has already been used (anti-replay)
    /// </summary>
    ReplayAttack = 2,

    /// <summary>
    /// Token HMAC verification failed
    /// </summary>
    InvalidHmac = 3,

    /// <summary>
    /// Token was generated for a different meter
    /// </summary>
    WrongMeter = 4,

    /// <summary>
    /// Token decryption failed
    /// </summary>
    DecryptionFailed = 5,

    /// <summary>
    /// Token type is not recognized
    /// </summary>
    UnknownTokenType = 6,

    /// <summary>
    /// CRC checksum mismatch in payload
    /// </summary>
    CrcMismatch = 7,

    /// <summary>
    /// Meter is in tampered state and requires clear token
    /// </summary>
    MeterTampered = 8,

    /// <summary>
    /// Token has expired (time-based tokens)
    /// </summary>
    Expired = 9
}
