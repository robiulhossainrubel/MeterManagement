namespace MeterManagement.Core.Enums;

/// <summary>
/// Tariff classification for different customer types
/// </summary>
public enum TariffClass
{
    /// <summary>
    /// Residential/domestic customers
    /// </summary>
    Residential = 1,

    /// <summary>
    /// Commercial/business customers
    /// </summary>
    Commercial = 2,

    /// <summary>
    /// Industrial customers with high consumption
    /// </summary>
    Industrial = 3,

    /// <summary>
    /// Agricultural customers
    /// </summary>
    Agricultural = 4,

    /// <summary>
    /// Government/institutional customers
    /// </summary>
    Government = 5,

    /// <summary>
    /// Lifeline tariff for low-income households
    /// </summary>
    Lifeline = 6
}
