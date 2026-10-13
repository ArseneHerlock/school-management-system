using Microsoft.EntityFrameworkCore;
using NewsService.Domain.Entities;
using NewsService.Domain.Enums;
using NewsService.Domain.Interfaces.Repositories;

namespace NewsService.Infrastructure.Persistence.Repositories;

public sealed class TinTucRepository : ITinTucRepository
{
    private readonly NewsDbContext _context;

    public TinTucRepository(NewsDbContext context)
    {
        _context = context;
    }

    public async Task<TinTuc?> LayTheoIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.TinTucs
            .IgnoreQueryFilters()
            .Include(t => t.ChiTiet)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public Task<(IReadOnlyList<TinTuc> Items, int Total)> LayDanhSachAsync(
        int trang,
        int soLuongMoiTrang,
        TrangThaiTinTuc? trangThai = null,
        PhamViApDung? phamVi = null,
        CancellationToken ct = default)
    {
        return LayDanhSachAsync(trang, soLuongMoiTrang, trangThai, phamVi, null, ct);
    }

    public async Task<(IReadOnlyList<TinTuc> Items, int Total)> LayDanhSachAsync(
        int trang,
        int soLuongMoiTrang,
        TrangThaiTinTuc? trangThai,
        PhamViApDung? phamVi,
        string? tuKhoa,
        CancellationToken ct = default)
    {
        if (trang < 1)
            throw new ArgumentOutOfRangeException(nameof(trang));
        if (soLuongMoiTrang is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(soLuongMoiTrang));

        var query = _context.TinTucs
            .AsNoTracking()
            .AsQueryable();

        if (trangThai.HasValue)
            query = query.Where(t => t.TrangThai == trangThai.Value);

        if (phamVi.HasValue)
        {
            query = query.Where(t =>
                t.PhamVi == phamVi.Value ||
                t.PhamVi == PhamViApDung.TatCa);
        }

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var trimmed = tuKhoa.Trim();
            query = query.Where(t => EF.Functions.ILike(t.TieuDe, $"%{trimmed}%") || (t.TomTat != null && EF.Functions.ILike(t.TomTat, $"%{trimmed}%")));
        }

        query = query
            .OrderByDescending(t => t.NgayTao)
            .ThenByDescending(t => t.Id);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((trang - 1) * soLuongMoiTrang)
            .Take(soLuongMoiTrang)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task ThemAsync(TinTuc tinTuc, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(tinTuc);
        await _context.TinTucs.AddAsync(tinTuc, ct);
    }

    public Task<bool> TonTaiAsync(Guid id, CancellationToken ct = default) =>
        _context.TinTucs
            .IgnoreQueryFilters()
            .AnyAsync(t => t.Id == id, ct);
}
