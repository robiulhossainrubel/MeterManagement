using MeterManagement.Core.DTOs;
using MeterManagement.Core.Entities;

namespace MeterManagement.Core.Interfaces;

/// <summary>
/// Service for meter registration and management
/// </summary>
public interface IMeterService
{
    /// <summary>
    /// Register a new meter in the system
    /// </summary>
    /// <param name="meter">The meter to register</param>
    /// <param name="deviceRootKey">Optional Base64 root key from device</param>
    Task<Meter> RegisterMeterAsync(Meter meter, string? deviceRootKey = null);

    /// <summary>
    /// Get meter by ID
    /// </summary>
    Task<Meter?> GetByIdAsync(int id);

    /// <summary>
    /// Get meter by meter number
    /// </summary>
    Task<Meter?> GetByMeterNumberAsync(string meterNumber);

    /// <summary>
    /// Get all meters with optional filtering
    /// </summary>
    Task<IEnumerable<Meter>> GetAllAsync(MeterFilterOptions? filter = null);

    /// <summary>
    /// Update meter information
    /// </summary>
    Task<Meter> UpdateAsync(Meter meter);

    /// <summary>
    /// Deactivate a meter
    /// </summary>
    Task<bool> DeactivateAsync(int meterId);

    /// <summary>
    /// Update meter balance (for sync from simulator)
    /// </summary>
    Task<bool> UpdateBalanceAsync(int meterId, decimal newBalance);

    /// <summary>
    /// Get meter statistics
    /// </summary>
    Task<MeterStatistics> GetStatisticsAsync();
    /// <summary>
    /// Provision a new meter with auto-generated identity and keys
    /// </summary>
    Task<MeterProvisioningResult> ProvisionNewMeterAsync(MeterProvisioningRequest request);
}

public class MeterProvisioningRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public int TariffId { get; set; }
}

public class MeterProvisioningResult
{
    public Meter Meter { get; set; } = null!;
    public string DeviceRootKey { get; set; } = string.Empty;
    public string InitialToken { get; set; } = string.Empty;
}
public class MeterFilterOptions
{
    public string? SearchTerm { get; set; }
    public Enums.MeterStatus? Status { get; set; }
    public int? TariffId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// Aggregated meter statistics
/// </summary>
public class MeterStatistics
{
    public int TotalMeters { get; set; }
    public int ActiveMeters { get; set; }
    public int SuspendedMeters { get; set; }
    public int TamperedMeters { get; set; }
    public decimal TotalBalance { get; set; }
    public int TodayTokens { get; set; }
    public decimal TodayRevenue { get; set; }
}
