using MeterManagement.Core.Entities;
using MeterManagement.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace MeterManagement.Data.Repositories;

/// <summary>
/// Repository for token operations
/// </summary>
public class TokenRepository
{
    private readonly ApplicationDbContext _context;

    public TokenRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Token?> GetByIdAsync(int id)
    {
        return await _context.Tokens
            .Include(t => t.Meter)
            .Include(t => t.GeneratedBy)
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<Token?> GetByValueAsync(string tokenValue)
    {
        tokenValue = tokenValue.Replace(" ", "");
        return await _context.Tokens
            .Include(t => t.Meter)
            .FirstOrDefaultAsync(t => t.TokenValue == tokenValue);
    }

    public async Task<IEnumerable<Token>> GetByMeterIdAsync(int meterId, int take = 50)
    {
        return await _context.Tokens
            .Where(t => t.MeterId == meterId)
            .OrderByDescending(t => t.GeneratedAt)
            .Take(take)
            .ToListAsync();
    }

    public async Task<IEnumerable<Token>> GetRecentAsync(int count = 50)
    {
        return await _context.Tokens
            .Include(t => t.Meter)
            .Include(t => t.GeneratedBy)
            .OrderByDescending(t => t.GeneratedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<Token> CreateAsync(Token token)
    {
        token.GeneratedAt = DateTime.UtcNow;
        _context.Tokens.Add(token);
        await _context.SaveChangesAsync();
        return token;
    }

    public async Task<bool> MarkAsUsedAsync(string tokenValue)
    {
        tokenValue = tokenValue.Replace(" ", "");
        var token = await _context.Tokens
            .FirstOrDefaultAsync(t => t.TokenValue == tokenValue);
        
        if (token == null || token.IsUsed)
            return false;

        token.IsUsed = true;
        token.UsedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<int> GetTodayCountAsync()
    {
        var today = DateTime.UtcNow.Date;
        return await _context.Tokens
            .Where(t => t.GeneratedAt >= today)
            .CountAsync();
    }

    public async Task<decimal> GetTodayRevenueAsync()
    {
        var today = DateTime.UtcNow.Date;
        return await _context.Tokens
            .Where(t => t.GeneratedAt >= today && t.TokenType == TokenType.Credit)
            .SumAsync(t => t.PaymentAmount ?? 0);
    }

    public async Task<IEnumerable<Token>> SearchAsync(
        int? meterId = null,
        TokenType? tokenType = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        bool? isUsed = null,
        int page = 1,
        int pageSize = 50)
    {
        var query = _context.Tokens
            .Include(t => t.Meter)
            .Include(t => t.GeneratedBy)
            .AsQueryable();

        if (meterId.HasValue)
            query = query.Where(t => t.MeterId == meterId.Value);

        if (tokenType.HasValue)
            query = query.Where(t => t.TokenType == tokenType.Value);

        if (fromDate.HasValue)
            query = query.Where(t => t.GeneratedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.GeneratedAt <= toDate.Value);

        if (isUsed.HasValue)
            query = query.Where(t => t.IsUsed == isUsed.Value);

        return await query
            .OrderByDescending(t => t.GeneratedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }
}
