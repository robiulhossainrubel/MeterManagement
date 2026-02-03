using MeterManagement.Core.Entities;
using MeterManagement.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace MeterManagement.Data.Repositories;

/// <summary>
/// Repository for tariff operations
/// </summary>
public class TariffRepository
{
    private readonly ApplicationDbContext _context;

    public TariffRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Tariff?> GetByIdAsync(int id)
    {
        return await _context.Tariffs.FindAsync(id);
    }

    public async Task<IEnumerable<Tariff>> GetAllAsync(bool activeOnly = false)
    {
        var query = _context.Tariffs.AsQueryable();
        
        if (activeOnly)
            query = query.Where(t => t.IsActive);

        return await query
            .OrderBy(t => t.TariffClass)
            .ThenBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<IEnumerable<Tariff>> GetByClassAsync(TariffClass tariffClass)
    {
        return await _context.Tariffs
            .Where(t => t.TariffClass == tariffClass && t.IsActive)
            .ToListAsync();
    }

    public async Task<Tariff> CreateAsync(Tariff tariff)
    {
        tariff.CreatedAt = DateTime.UtcNow;
        _context.Tariffs.Add(tariff);
        await _context.SaveChangesAsync();
        return tariff;
    }

    public async Task<Tariff> UpdateAsync(Tariff tariff)
    {
        _context.Tariffs.Update(tariff);
        await _context.SaveChangesAsync();
        return tariff;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var tariff = await _context.Tariffs.FindAsync(id);
        if (tariff == null) return false;

        // Check if any meters are using this tariff
        var inUse = await _context.Meters.AnyAsync(m => m.CurrentTariffId == id);
        if (inUse) return false;

        _context.Tariffs.Remove(tariff);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<Tariff?> GetDefaultAsync()
    {
        return await _context.Tariffs
            .Where(t => t.IsActive && t.TariffClass == TariffClass.Residential)
            .OrderByDescending(t => t.EffectiveFrom)
            .FirstOrDefaultAsync();
    }
}
