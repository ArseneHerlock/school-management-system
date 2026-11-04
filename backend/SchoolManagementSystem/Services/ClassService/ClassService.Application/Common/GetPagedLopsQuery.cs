using System.Data;
using System.Data.Common;
using ClassService.Application.DTOs;
using ClassService.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ClassService.Application.Queries
{
    public class GetPagedLopsQuery : IRequest<PagedLopResult>
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public Guid? KhoiId { get; set; }
    }

    public class GetPagedLopsQueryHandler : IRequestHandler<GetPagedLopsQuery, PagedLopResult>
    {
        private readonly IClassDbContext _context;

        public GetPagedLopsQueryHandler(IClassDbContext context)
        {
            _context = context;
        }

        public async Task<PagedLopResult> Handle(GetPagedLopsQuery request, CancellationToken cancellationToken)
        {
            var page = request.Page < 1 ? 1 : request.Page;
            var pageSize = request.PageSize < 1 ? 20 : (request.PageSize > 100 ? 100 : request.PageSize);
            var offset = (page - 1) * pageSize;

            var db = (_context as DbContext)?.Database;
            if (db == null)
            {
                return new PagedLopResult { Page = page, PageSize = pageSize };
            }

            var conn = db.GetDbConnection();
            if (conn.State != ConnectionState.Open)
            {
                await conn.OpenAsync(cancellationToken);
            }

            var searchPattern = string.IsNullOrWhiteSpace(request.Search) ? null : $"%{request.Search.Trim()}%";

            using var countCmd = conn.CreateCommand();
            countCmd.CommandText = @"
                SELECT COUNT(*)
                FROM ""Lop"" l
                LEFT JOIN ""Khoi"" k ON l.""KhoiId"" = k.""Id""
                LEFT JOIN ""staff"" s ON (l.""GiaoVienChuNhiemId"" = s.""StaffId"" OR l.""GiaoVienChuNhiemId"" = s.""UserId"")
                WHERE (@khoiId IS NULL OR l.""KhoiId"" = @khoiId)
                  AND (@search IS NULL OR l.""TenLop"" ILIKE @search OR l.""NamHoc"" ILIKE @search OR k.""TenKhoi"" ILIKE @search OR s.""FullName"" ILIKE @search)";

            AddParam(countCmd, "@khoiId", (object?)request.KhoiId ?? DBNull.Value, DbType.Guid);
            AddParam(countCmd, "@search", (object?)searchPattern ?? DBNull.Value, DbType.String);

            var totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync(cancellationToken));

            using var dataCmd = conn.CreateCommand();
            dataCmd.CommandText = @"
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
                WHERE (@khoiId IS NULL OR l.""KhoiId"" = @khoiId)
                  AND (@search IS NULL OR l.""TenLop"" ILIKE @search OR l.""NamHoc"" ILIKE @search OR k.""TenKhoi"" ILIKE @search OR s.""FullName"" ILIKE @search OR s2.""FullName"" ILIKE @search)
                ORDER BY l.""TenLop"" ASC
                LIMIT @limit OFFSET @offset";

            AddParam(dataCmd, "@khoiId", (object?)request.KhoiId ?? DBNull.Value, DbType.Guid);
            AddParam(dataCmd, "@search", (object?)searchPattern ?? DBNull.Value, DbType.String);
            AddParam(dataCmd, "@limit", pageSize, DbType.Int32);
            AddParam(dataCmd, "@offset", offset, DbType.Int32);

            var items = new List<LopDto>();
            using var reader = await dataCmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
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

            return new PagedLopResult
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        private static void AddParam(DbCommand cmd, string name, object value, DbType type)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value;
            p.DbType = type;
            cmd.Parameters.Add(p);
        }
    }
}
