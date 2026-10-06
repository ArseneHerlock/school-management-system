using NewsService.Application.Interfaces;
using NewsService.Infrastructure.Persistence;

namespace NewsService.Infrastructure;

public class UnitOfWork : IUnitOfWork
{
    private readonly NewsDbContext _context;

    public UnitOfWork(NewsDbContext context)
    {
        _context = context;
    }

    public Task<int> LuuAsync(CancellationToken ct = default)
        => _context.SaveChangesAsync(ct);
}
