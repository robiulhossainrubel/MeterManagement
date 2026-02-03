using MeterManagement.Core.Entities;
using MeterManagement.Core.Enums;
using MeterManagement.Data.Repositories;

namespace MeterManagement.Services;

/// <summary>
/// Service for tariff management
/// </summary>
public class TariffService
{
    private readonly TariffRepository _tariffRepo;
    private readonly AuditLogRepository _auditRepo;

    public TariffService(TariffRepository tariffRepo, AuditLogRepository auditRepo)
    {
        _tariffRepo = tariffRepo;
        _auditRepo = auditRepo;
    }

    public async Task<IEnumerable<Tariff>> GetAllAsync(bool activeOnly = false)
    {
        return await _tariffRepo.GetAllAsync(activeOnly);
    }

    public async Task<Tariff?> GetByIdAsync(int id)
    {
        return await _tariffRepo.GetByIdAsync(id);
    }

    public async Task<Tariff> CreateAsync(Tariff tariff, int? userId = null)
    {
        var created = await _tariffRepo.CreateAsync(tariff);

        await _auditRepo.CreateAsync(new AuditLog
        {
            UserId = userId,
            Action = "TariffCreated",
            EntityType = "Tariff",
            EntityId = created.Id,
            NewValues = $"{{\"name\":\"{tariff.Name}\",\"rate\":{tariff.RatePerKwh}}}"
        });

        return created;
    }

    public async Task<Tariff> UpdateAsync(Tariff tariff, int? userId = null)
    {
        var updated = await _tariffRepo.UpdateAsync(tariff);

        await _auditRepo.CreateAsync(new AuditLog
        {
            UserId = userId,
            Action = "TariffUpdated",
            EntityType = "Tariff",
            EntityId = tariff.Id,
            NewValues = $"{{\"name\":\"{tariff.Name}\",\"rate\":{tariff.RatePerKwh}}}"
        });

        return updated;
    }

    public async Task<bool> DeleteAsync(int id, int? userId = null)
    {
        var result = await _tariffRepo.DeleteAsync(id);

        if (result)
        {
            await _auditRepo.CreateAsync(new AuditLog
            {
                UserId = userId,
                Action = "TariffDeleted",
                EntityType = "Tariff",
                EntityId = id
            });
        }

        return result;
    }
}

/// <summary>
/// Service for audit logging and reports
/// </summary>
public class AuditService
{
    private readonly AuditLogRepository _auditRepo;

    public AuditService(AuditLogRepository auditRepo)
    {
        _auditRepo = auditRepo;
    }

    public async Task LogAsync(int? userId, string action, string entityType, int? entityId = null, 
        string? oldValues = null, string? newValues = null, string? ipAddress = null, string? details = null)
    {
        await _auditRepo.CreateAsync(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OldValues = oldValues,
            NewValues = newValues,
            IpAddress = ipAddress,
            Details = details
        });
    }

    public async Task<IEnumerable<AuditLog>> GetRecentAsync(int count = 100)
    {
        return await _auditRepo.GetRecentAsync(count);
    }

    public async Task<IEnumerable<AuditLog>> SearchAsync(
        int? userId = null,
        string? action = null,
        string? entityType = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int page = 1,
        int pageSize = 50)
    {
        return await _auditRepo.SearchAsync(userId, action, entityType, fromDate, toDate, page, pageSize);
    }
}
