using Microsoft.EntityFrameworkCore;
using NewsService.Domain.Entities;
using NewsService.Domain.Enums;
using NewsService.Domain.Interfaces.Repositories;

namespace NewsService.Infrastructure.Persistence.Repositories;

public class TinTucRepository : ITinTucRepository
{
    private readonly NewsDbContext _context;

    public TinTucRepository(NewsDbContext context)
    {
        _context = context;
    }

    public async Task<TinTuc?> LayTheoIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.TinTucs
            .IgnoreQueryFilters()          // bao gom ca ban nhap va da xoa
            .Include(t => t.ChiTiet)
            .Include(t => t.DanhSachMedia)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<(IReadOnlyList<TinTuc> Items, int Total)> LayDanhSachAsync(
        int trang,
        int soLuongMoiTrang,
        TrangThaiTinTuc? trangThai = null,
        PhamViApDung? phamVi = null,
        CancellationToken ct = default)
    {
        var query = _context.TinTucs
            .Include(t => t.DanhSachMedia)
            .AsNoTracking()
            .AsQueryable();

        if (trangThai.HasValue)
            query = query.Where(t => t.TrangThai == trangThai.Value);

        if (phamVi.HasValue)
            query = query.Where(t => t.PhamVi == phamVi.Value || t.PhamVi == PhamViApDung.TatCa);

        query = query.OrderByDescending(t => t.NgayTao);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((trang - 1) * soLuongMoiTrang)
            .Take(soLuongMoiTrang)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task ThemAsync(TinTuc tinTuc, CancellationToken ct = default)
    {
        await _context.TinTucs.AddAsync(tinTuc, ct);
    }

    public async Task<bool> TonTaiAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.TinTucs
            .IgnoreQueryFilters()
            .AnyAsync(t => t.Id == id, ct);
    }
}
