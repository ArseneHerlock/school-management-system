using System.Data;
using ClassService.Application.DTOs;
using ClassService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace ClassService.Application.Queries
{
    public class GetAllLopsQuery : IRequest<List<LopDto>> { }

    public class GetAllLopsQueryHandler : IRequestHandler<GetAllLopsQuery, List<LopDto>>
    {
        private readonly IClassDbContext _context;
        private readonly IRedisCacheService _cache;

        public GetAllLopsQueryHandler(IClassDbContext context, IRedisCacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<List<LopDto>> Handle(GetAllLopsQuery request, CancellationToken cancellationToken)
        {
            return await _cache.GetOrCreateAsync(
                "sms:class:list:enriched_v2",
                async ct =>
                {
                    var db = (_context as DbContext)?.Database;
                    if (db == null)
                    {
                        return await _context.Lops.AsNoTracking().Select(l => new LopDto
                        {
                            Id = l.Id,
                            TenLop = l.TenLop,
                            SiSo = l.SiSo,
                            NamHoc = l.NamHoc,
                            GiaoVienChuNhiemId = l.GiaoVienChuNhiemId,
                            KhoiId = l.KhoiId,
                            SiSoThucTe = l.HocSinhLops.Count
                        }).ToListAsync(ct);
                    }

                    var conn = db.GetDbConnection();
                    if (conn.State != ConnectionState.Open)
                    {
                        await conn.OpenAsync(ct);
                    }

                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
                        SELECT l.""Id"", l.""TenLop"", l.""SiSo"", l.""NamHoc"", l.""GiaoVienChuNhiemId"", l.""KhoiId"",
                               COALESCE(hsl.""Count"", 0) AS ""SiSoThucTe"",
                               k.""TenKhoi"" AS ""TenKhoi"",
                               s.""FullName"" AS ""TenGiaoVienChuNhiem"",
                               l.""GiaoVienPhuId"",
                               s2.""FullName"" AS ""TenGiaoVienPhu""
                        FROM ""Lop"" l
                        LEFT JOIN (
                            SELECT ""LopId"", COUNT(*) AS ""Count""
                            FROM ""HocSinhLop""
                            GROUP BY ""LopId""
                        ) hsl ON l.""Id"" = hsl.""LopId""
                        LEFT JOIN ""Khoi"" k ON l.""KhoiId"" = k.""Id""
                        LEFT JOIN ""staff"" s ON (l.""GiaoVienChuNhiemId"" = s.""StaffId"" OR l.""GiaoVienChuNhiemId"" = s.""UserId"")
                        LEFT JOIN ""staff"" s2 ON (l.""GiaoVienPhuId"" = s2.""StaffId"" OR l.""GiaoVienPhuId"" = s2.""UserId"")
                        ORDER BY l.""TenLop"" ASC";

                    var items = new List<LopDto>();
                    using var reader = await cmd.ExecuteReaderAsync(ct);
                    while (await reader.ReadAsync(ct))
                    {
                        items.Add(new LopDto
                        {
                            Id = reader.GetGuid(0),
                            TenLop = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                            SiSo = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                            NamHoc = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                            GiaoVienChuNhiemId = reader.IsDBNull(4) ? Guid.Empty : reader.GetGuid(4),
                            KhoiId = reader.IsDBNull(5) ? Guid.Empty : reader.GetGuid(5),
                            SiSoThucTe = Convert.ToInt32(reader.GetValue(6)),
                            TenKhoi = reader.IsDBNull(7) ? null : reader.GetString(7),
                            TenGiaoVienChuNhiem = reader.IsDBNull(8) ? null : reader.GetString(8),
                            GiaoVienPhuId = reader.IsDBNull(9) ? null : reader.GetGuid(9),
                            TenGiaoVienPhu = reader.IsDBNull(10) ? null : reader.GetString(10),
                        });
                    }
                    return items;
                },
                TimeSpan.FromMinutes(5),
                cancellationToken);
        }
    }
}
