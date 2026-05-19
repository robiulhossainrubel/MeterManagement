using MeterManagement.Core.DTOs;
using MeterManagement.Core.Entities;
using MeterManagement.Core.Enums;
using MeterManagement.Core.Interfaces;
using MeterManagement.Data.Repositories;

namespace MeterManagement.Services;

/// <summary>
/// Service for meter registration and management
/// </summary>
public class MeterRegistrationService : IMeterService
{
    private readonly MeterRepository _meterRepo;
    private readonly TariffRepository _tariffRepo;
    private readonly TokenRepository _tokenRepo;
    private readonly IKeyManagementService _keyService;
    private readonly AuditLogRepository _auditRepo;

    public MeterRegistrationService(
        MeterRepository meterRepo,
        TariffRepository tariffRepo,
        TokenRepository tokenRepo,
        IKeyManagementService keyService,
        AuditLogRepository auditRepo)
    {
        _meterRepo = meterRepo;
        _tariffRepo = tariffRepo;
        _tokenRepo = tokenRepo;
        _keyService = keyService;
        _auditRepo = auditRepo;
    }

    public async Task<Meter> RegisterMeterAsync(Meter meter, string? deviceRootKey = null)
    {
        // Validate meter number doesn't exist
        if (await _meterRepo.ExistsAsync(meter.MeterNumber))
        {
            throw new InvalidOperationException($"Meter number {meter.MeterNumber} already exists");
        }

        // Set default tariff if not specified
        if (meter.CurrentTariffId == 0)
        {
            var defaultTariff = await _tariffRepo.GetDefaultAsync();
            if (defaultTariff != null)
            {
                meter.CurrentTariffId = defaultTariff.Id;
            }
        }

        // Set defaults
        meter.Status = MeterStatus.Active;
        meter.TokenCounter = 0;
        meter.CurrentBalance = 0;
        meter.InstalledDate = DateTime.UtcNow;

        // Create meter
        var createdMeter = await _meterRepo.CreateAsync(meter);

        // Generate cryptographic keys (using device root key if provided)
        await _keyService.GenerateKeysForMeterAsync(createdMeter.Id, createdMeter.MeterNumber, deviceRootKey);

        // Audit log
        await _auditRepo.CreateAsync(new AuditLog
        {
            Action = "MeterRegistered",
            EntityType = "Meter",
            EntityId = createdMeter.Id,
            NewValues = $"{{\"meterNumber\":\"{meter.MeterNumber}\",\"customer\":\"{meter.CustomerName}\"}}"
        });

        return createdMeter;
    }

    public async Task<Meter?> GetByIdAsync(int id)
    {
        return await _meterRepo.GetByIdAsync(id);
    }

    public async Task<Meter?> GetByMeterNumberAsync(string meterNumber)
    {
        return await _meterRepo.GetByMeterNumberAsync(meterNumber);
    }

    public async Task<IEnumerable<Meter>> GetAllAsync(MeterFilterOptions? filter = null)
    {
        return await _meterRepo.GetAllAsync(
            filter?.SearchTerm,
            filter?.Status,
            filter?.TariffId,
            filter?.Page ?? 1,
            filter?.PageSize ?? 20);
    }

    public async Task<Meter> UpdateAsync(Meter meter)
    {
        return await _meterRepo.UpdateAsync(meter);
    }

    public async Task<bool> DeactivateAsync(int meterId)
    {
        var meter = await _meterRepo.GetByIdAsync(meterId);
        if (meter == null) return false;

        meter.Status = MeterStatus.Decommissioned;
        await _meterRepo.UpdateAsync(meter);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Action = "MeterDeactivated",
            EntityType = "Meter",
            EntityId = meterId,
            Details = $"Meter {meter.MeterNumber} decommissioned"
        });

        return true;
    }

    public async Task<bool> UpdateBalanceAsync(int meterId, decimal newBalance)
    {
        var meter = await _meterRepo.GetByIdAsync(meterId);
        if (meter == null) return false;

        var oldBalance = meter.CurrentBalance;
        meter.CurrentBalance = newBalance;
        await _meterRepo.UpdateAsync(meter);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Action = "BalanceUpdated",
            EntityType = "Meter",
            EntityId = meterId,
            OldValues = $"{{\"balance\":{oldBalance}}}",
            NewValues = $"{{\"balance\":{newBalance}}}"
        });

        return true;
    }

    public async Task<MeterStatistics> GetStatisticsAsync()
    {
        var statusCounts = await _meterRepo.GetStatusCountsAsync();
        var totalBalance = await _meterRepo.GetTotalBalanceAsync();
        var todayTokens = await _tokenRepo.GetTodayCountAsync();
        var todayRevenue = await _tokenRepo.GetTodayRevenueAsync();

        return new MeterStatistics
        {
            TotalMeters = statusCounts.Values.Sum(),
            ActiveMeters = statusCounts.GetValueOrDefault(MeterStatus.Active, 0),
            SuspendedMeters = statusCounts.GetValueOrDefault(MeterStatus.Suspended, 0),
            TamperedMeters = statusCounts.GetValueOrDefault(MeterStatus.Tampered, 0),
            TotalBalance = totalBalance,
            TodayTokens = todayTokens,
            TodayRevenue = todayRevenue
        };
    }

    public async Task<MeterProvisioningResult> ProvisionNewMeterAsync(MeterProvisioningRequest request)
    {
        // 1. Generate Unique Meter Number
        // Format: 10 + 9 random digits (11 digits total)
        string meterNumber;
        int attempts = 0;
        do
        {
            if (attempts++ > 10) throw new InvalidOperationException("Failed to generate unique meter number");
            var randomPart = Random.Shared.NextInt64(100000000, 999999999);
            meterNumber = $"10{randomPart}";
        } while (await _meterRepo.ExistsAsync(meterNumber));

        // 2. Generate Serial Number
        // Format: SN-MMYY-XXXX (Hex)
        var serialNumber = $"SN-{DateTime.UtcNow:MMyy}-{Random.Shared.Next(0, 0xFFFF):X4}";

        // 3. Generate Device Root Key
        // 32 bytes (256 bits)
        var rootKeyBytes = MeterManagement.Crypto.KeyDerivation.GenerateRandomKey(32);
        var rootKeyBase64 = Convert.ToBase64String(rootKeyBytes);

        // 4. Create Meter Entity
        var meter = new Meter
        {
            MeterNumber = meterNumber,
            SerialNumber = serialNumber,
            CustomerName = request.CustomerName,
            CustomerPhone = request.CustomerPhone,
            Location = request.Location,
            CurrentTariffId = request.TariffId,
            Status = MeterStatus.Active,
            InstalledDate = DateTime.UtcNow,
            TokenCounter = 0,
            CurrentBalance = 0
        };

        // 5. Register Meter (encrypts and stores key)
        var registeredMeter = await RegisterMeterAsync(meter, rootKeyBase64);

        // 6. Return Result (Provisioning success)
        return new MeterProvisioningResult
        {
            Meter = registeredMeter,
            DeviceRootKey = rootKeyBase64,
            InitialToken = "" // Optional: Could generate a credit token here if needed
        };
    }
}
