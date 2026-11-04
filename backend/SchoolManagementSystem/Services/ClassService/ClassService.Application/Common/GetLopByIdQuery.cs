using ClassService.Application.DTOs;
using ClassService.Application.Interfaces;
using MediatR;
using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace ClassService.Application.Queries
{
    public class GetLopByIdQuery : IRequest<LopDto?>
    {
        public Guid Id { get; set; }
    }

    public class GetLopByIdQueryHandler : IRequestHandler<GetLopByIdQuery, LopDto?>
    {
        private readonly IClassDbContext _context;
        private readonly IRedisCacheService _cache;

        public GetLopByIdQueryHandler(IClassDbContext context, IRedisCacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<LopDto?> Handle(GetLopByIdQuery request, CancellationToken cancellationToken)
        {
            return await _cache.GetOrCreateAsync(
                $"sms:class:detail:{request.Id}",
                async ct =>
                {
                    var db = (_context as DbContext)?.Database;
                    if (db is null)
                    {
                        var lop = await _context.Lops.AsNoTracking().FirstOrDefaultAsync(l => l.Id == request.Id, ct);
                        return lop is null ? null : new LopDto
                        {
                            Id = lop.Id,
                            TenLop = lop.TenLop,
                            SiSo = lop.SiSo,
                            NamHoc = lop.NamHoc,
                            GiaoVienChuNhiemId = lop.GiaoVienChuNhiemId,
                            GiaoVienPhuId = lop.GiaoVienPhuId,
                            KhoiId = lop.KhoiId,
                            SiSoThucTe = lop.HocSinhLops.Count
                        };
                    }

                    var connection = db.GetDbConnection();
                    if (connection.State != ConnectionState.Open) await connection.OpenAsync(ct);
                    using var command = connection.CreateCommand();
                    command.CommandText = @"
                        SELECT l.""Id"", l.""TenLop"", l.""SiSo"", l.""NamHoc"", l.""GiaoVienChuNhiemId"", l.""KhoiId"",
                               COALESCE(hsl.""Count"", 0), k.""TenKhoi"", s.""FullName"",
                               l.""GiaoVienPhuId"", s2.""FullName"" AS ""TenGiaoVienPhu""
                        FROM ""Lop"" l
                        LEFT JOIN (SELECT ""LopId"", COUNT(*) AS ""Count"" FROM ""HocSinhLop"" GROUP BY ""LopId"") hsl ON l.""Id"" = hsl.""LopId""
                        LEFT JOIN ""Khoi"" k ON l.""KhoiId"" = k.""Id""
                        LEFT JOIN ""staff"" s ON (l.""GiaoVienChuNhiemId"" = s.""StaffId"" OR l.""GiaoVienChuNhiemId"" = s.""UserId"")
                        LEFT JOIN ""staff"" s2 ON (l.""GiaoVienPhuId"" = s2.""StaffId"" OR l.""GiaoVienPhuId"" = s2.""UserId"")
                        WHERE l.""Id"" = @id";
                    var id = command.CreateParameter();
                    id.ParameterName = "@id";
                    id.DbType = DbType.Guid;
                    id.Value = request.Id;
                    command.Parameters.Add(id);
                    using var reader = await command.ExecuteReaderAsync(ct);
                    if (!await reader.ReadAsync(ct)) return null;
                    return new LopDto
                    {
                        Id = reader.GetGuid(0),
                        TenLop = reader.GetString(1),
                        SiSo = reader.GetInt32(2),
                        NamHoc = reader.GetString(3),
                        GiaoVienChuNhiemId = reader.GetGuid(4),
                        KhoiId = reader.GetGuid(5),
                        SiSoThucTe = Convert.ToInt32(reader.GetValue(6)),
                        TenKhoi = reader.IsDBNull(7) ? null : reader.GetString(7),
                        TenGiaoVienChuNhiem = reader.IsDBNull(8) ? null : reader.GetString(8),
                        GiaoVienPhuId = reader.IsDBNull(9) ? null : reader.GetGuid(9),
                        TenGiaoVienPhu = reader.IsDBNull(10) ? null : reader.GetString(10),
                    };
                },
                TimeSpan.FromMinutes(15),
                cancellationToken);
        }
    }
}
