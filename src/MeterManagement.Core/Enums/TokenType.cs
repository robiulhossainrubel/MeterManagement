namespace MeterManagement.Core.Enums;

/// <summary>
/// Types of tokens that can be generated and processed by the meter
/// </summary>
public enum TokenType
{
    /// <summary>
    /// Credit/Recharge token - adds kWh to meter balance
    /// Token code: 00
    /// </summary>
    Credit = 0,

    /// <summary>
    /// Tariff update token - changes the rate per kWh
    /// Token code: 01
    /// </summary>
    Tariff = 1,

    /// <summary>
    /// Configuration token - updates meter settings
    /// Token code: 02
    /// </summary>
    Configuration = 2,

    /// <summary>
    /// Clear tamper token - resets tamper flag on meter
    /// Token code: 03
    /// </summary>
    ClearTamper = 3,

    /// <summary>
    /// Key change token - rotates meter encryption keys
    /// Token code: 04
    /// </summary>
    KeyChange = 4,

    /// <summary>
    /// Test token - for system testing purposes
    /// Token code: 99
    /// </summary>
    Test = 99
}
