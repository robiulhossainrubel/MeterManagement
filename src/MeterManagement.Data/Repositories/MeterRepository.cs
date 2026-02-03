using MeterManagement.Core.Entities;
using MeterManagement.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace MeterManagement.Data.Repositories;

/// <summary>
/// Repository for meter operations
/// </summary>
public class MeterRepository
{
    private readonly ApplicationDbContext _context;

    public MeterRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Meter?> GetByIdAsync(int id)
    {
        return await _context.Meters
            .Include(m => m.CurrentTariff)
            .Include(m => m.MeterKey)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<Meter?> GetByMeterNumberAsync(string meterNumber)
    {
        return await _context.Meters
            .Include(m => m.CurrentTariff)
            .Include(m => m.MeterKey)
            .FirstOrDefaultAsync(m => m.MeterNumber == meterNumber);
    }

    public async Task<IEnumerable<Meter>> GetAllAsync(
        string? search = null,
        MeterStatus? status = null,
        int? tariffId = null,
        int page = 1,
        int pageSize = 20)
    {
        var query = _context.Meters
            .Include(m => m.CurrentTariff)
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(m => 
                m.MeterNumber.Contains(search) ||
                m.CustomerName.Contains(search) ||
                m.Location.Contains(search));
        }

        if (status.HasValue)
        {
            query = query.Where(m => m.Status == status.Value);
        }

        if (tariffId.HasValue)
        {
            query = query.Where(m => m.CurrentTariffId == tariffId.Value);
        }

        return await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<int> GetCountAsync(string? search = null, MeterStatus? status = null)
    {
        var query = _context.Meters.AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(m => 
                m.MeterNumber.Contains(search) ||
                m.CustomerName.Contains(search));
        }

        if (status.HasValue)
        {
            query = query.Where(m => m.Status == status.Value);
        }

        return await query.CountAsync();
    }

    public async Task<Meter> CreateAsync(Meter meter)
    {
        meter.CreatedAt = DateTime.UtcNow;
        meter.UpdatedAt = DateTime.UtcNow;
        _context.Meters.Add(meter);
        await _context.SaveChangesAsync();
        return meter;
    }

    public async Task<Meter> UpdateAsync(Meter meter)
    {
        meter.UpdatedAt = DateTime.UtcNow;
        _context.Meters.Update(meter);
        await _context.SaveChangesAsync();
        return meter;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var meter = await _context.Meters.FindAsync(id);
        if (meter == null) return false;

        _context.Meters.Remove(meter);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ExistsAsync(string meterNumber)
    {
        return await _context.Meters.AnyAsync(m => m.MeterNumber == meterNumber);
    }

    public async Task<decimal> GetTotalBalanceAsync()
    {
        return await _context.Meters.SumAsync(m => m.CurrentBalance);
    }

    public async Task<Dictionary<MeterStatus, int>> GetStatusCountsAsync()
    {
        return await _context.Meters
            .GroupBy(m => m.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count);
    }
}
