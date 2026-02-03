using MeterManagement.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace MeterManagement.Data.Repositories;

/// <summary>
/// Repository for meter key operations
/// </summary>
public class MeterKeyRepository
{
    private readonly ApplicationDbContext _context;

    public MeterKeyRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<MeterKey?> GetByMeterIdAsync(int meterId)
    {
        return await _context.MeterKeys
            .Include(k => k.Meter)
            .FirstOrDefaultAsync(k => k.MeterId == meterId && k.IsActive);
    }

    public async Task<MeterKey> CreateAsync(MeterKey meterKey)
    {
        meterKey.CreatedAt = DateTime.UtcNow;
        _context.MeterKeys.Add(meterKey);
        await _context.SaveChangesAsync();
        return meterKey;
    }

    public async Task<MeterKey> UpdateAsync(MeterKey meterKey)
    {
        _context.MeterKeys.Update(meterKey);
        await _context.SaveChangesAsync();
        return meterKey;
    }

    public async Task<bool> DeactivateAsync(int meterId)
    {
        var key = await _context.MeterKeys
            .FirstOrDefaultAsync(k => k.MeterId == meterId && k.IsActive);
        
        if (key == null) return false;

        key.IsActive = false;
        await _context.SaveChangesAsync();
        return true;
    }
}

/// <summary>
/// Repository for audit log operations
/// </summary>
public class AuditLogRepository
{
    private readonly ApplicationDbContext _context;

    public AuditLogRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AuditLog> CreateAsync(AuditLog log)
    {
        log.Timestamp = DateTime.UtcNow;
        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
        return log;
    }

    public async Task<IEnumerable<AuditLog>> GetRecentAsync(int count = 100)
    {
        return await _context.AuditLogs
            .Include(l => l.User)
            .OrderByDescending(l => l.Timestamp)
            .Take(count)
            .ToListAsync();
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
        var query = _context.AuditLogs
            .Include(l => l.User)
            .AsQueryable();

        if (userId.HasValue)
            query = query.Where(l => l.UserId == userId.Value);

        if (!string.IsNullOrEmpty(action))
            query = query.Where(l => l.Action.Contains(action));

        if (!string.IsNullOrEmpty(entityType))
            query = query.Where(l => l.EntityType == entityType);

        if (fromDate.HasValue)
            query = query.Where(l => l.Timestamp >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(l => l.Timestamp <= toDate.Value);

        return await query
            .OrderByDescending(l => l.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }
}

/// <summary>
/// Repository for user operations
/// </summary>
public class UserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _context.Users.FindAsync(id);
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Username == username);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<IEnumerable<User>> GetAllAsync()
    {
        return await _context.Users
            .OrderBy(u => u.Username)
            .ToListAsync();
    }

    public async Task<User> CreateAsync(User user)
    {
        user.CreatedAt = DateTime.UtcNow;
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task<User> UpdateAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task UpdateLastLoginAsync(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user != null)
        {
            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }
}
