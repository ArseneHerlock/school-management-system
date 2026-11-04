using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using HealthService.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HealthService.API.Controllers
{
    [ApiController]
    [AllowAnonymous]
    public class HealthExtendedController : ControllerBase
    {
        private readonly HealthDbContext _db;

        public HealthExtendedController(HealthDbContext db)
        {
            _db = db;
        }

        private async Task<List<Dictionary<string, object?>>> QueryRowsAsync(
            string sql,
            CancellationToken ct,
            params (string Name, object? Value)[] parameters)
        {
            var conn = _db.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open)
                await conn.OpenAsync(ct);

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            foreach (var (name, val) in parameters)
            {
                var p = cmd.CreateParameter();
                p.ParameterName = name;
                p.Value = val ?? DBNull.Value;
                cmd.Parameters.Add(p);
            }

            var rows = new List<Dictionary<string, object?>>();
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var dict = new Dictionary<string, object?>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    dict[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                }
                rows.Add(dict);
            }
            return rows;
        }

        // ─────────────────────────────────────────────────────────────────────
        // 1. MEDICATIONS (/api/SucKhoe/medications & /api/medications)
        // ─────────────────────────────────────────────────────────────────────

        [HttpGet("api/SucKhoe/medications")]
        [HttpGet("api/medications")]
        public async Task<IActionResult> GetMedications(
            [FromQuery] string? childId,
            [FromQuery] string? classId,
            [FromQuery] string? date,
            [FromQuery] bool allDates = false,
            CancellationToken ct = default)
        {
            var sql = @"
                SELECT 
                    d.*,
                    h.""TenHocSinh"",
                    h.""NgaySinh"",
                    h.""GioiTinh"",
                    h.""LopId"",
                    l.""TenLop""
                FROM ""DonDanThuoc"" d
                LEFT JOIN ""HocSinh"" h ON d.""HocSinhId"" = h.""Id""
                LEFT JOIN ""Lop"" l ON h.""LopId"" = l.""Id""
                WHERE 1=1
            ";

            var paramList = new List<(string, object?)>();

            if (!string.IsNullOrWhiteSpace(childId) && Guid.TryParse(childId, out var cGuid))
            {
                sql += @" AND d.""HocSinhId"" = @childId";
                paramList.Add(("@childId", cGuid));
            }

            if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var clsGuid))
            {
                sql += @" AND h.""LopId"" = @classId";
                paramList.Add(("@classId", clsGuid));
            }

            if (!allDates)
            {
                var targetDate = !string.IsNullOrWhiteSpace(date) && date.Length >= 10
                    ? date[..10]
                    : DateTime.UtcNow.ToString("yyyy-MM-dd");
                sql += @" AND d.""NgayUong"" = @ngayUong::date";
                paramList.Add(("@ngayUong", targetDate));
            }

            sql += @" ORDER BY d.""NgayUong"" DESC, d.""GioUongDuKien"" ASC";

            var rows = await QueryRowsAsync(sql, ct, paramList.ToArray());
            return Ok(rows);
        }

        [HttpPost("api/SucKhoe/medications")]
        [HttpPost("api/medications")]
        public async Task<IActionResult> CreateMedication([FromBody] JsonElement body, CancellationToken ct)
        {
            string GetStr(string prop) =>
                body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

            var hocSinhIdStr = GetStr("hocSinhId");
            var phuHuynhIdStr = GetStr("phuHuynhId");
            var tenNguoiGui = GetStr("tenNguoiGui");
            var tenThuoc = GetStr("tenThuoc");
            var lieuLuong = GetStr("lieuLuong");
            var gioUongDuKien = GetStr("gioUongDuKien");
            var ngayUong = GetStr("ngayUong");
            var loiNhan = GetStr("loiNhan");
            var hinhAnhThuoc = GetStr("hinhAnhThuoc");
            var baoQuan = GetStr("baoQuan");

            if (!Guid.TryParse(hocSinhIdStr, out var hsGuid) ||
                string.IsNullOrWhiteSpace(tenThuoc) ||
                string.IsNullOrWhiteSpace(lieuLuong) ||
                string.IsNullOrWhiteSpace(gioUongDuKien))
            {
                return BadRequest(new { error = "Vui lòng điền đầy đủ các thông tin bắt buộc (Bé, Tên thuốc, Liều lượng, Giờ uống)." });
            }

            var targetDate = !string.IsNullOrWhiteSpace(ngayUong) && ngayUong.Length >= 10
                ? ngayUong[..10]
                : DateTime.UtcNow.ToString("yyyy-MM-dd");

            Guid? phGuid = Guid.TryParse(phuHuynhIdStr, out var g) ? g : null;

            var rows = await QueryRowsAsync(@"
                INSERT INTO ""DonDanThuoc"" (
                    ""HocSinhId"", ""PhuHuynhId"", ""TenNguoiGui"", ""TenThuoc"", ""LieuLuong"",
                    ""GioUongDuKien"", ""NgayUong"", ""LoiNhan"", ""HinhAnhThuoc"", ""BaoQuan"", ""TrangThai""
                ) VALUES (
                    @hsId, @phId, @nguoiGui, @tenThuoc, @lieuLuong, @gioUong, @ngayUong::date, @loiNhan, @hinhAnh, @baoQuan, 'CHO_TIEP_NHAN'
                ) RETURNING *
            ", ct,
                ("@hsId", hsGuid),
                ("@phId", phGuid),
                ("@nguoiGui", string.IsNullOrWhiteSpace(tenNguoiGui) ? "Phụ huynh" : tenNguoiGui),
                ("@tenThuoc", tenThuoc),
                ("@lieuLuong", lieuLuong),
                ("@gioUong", gioUongDuKien),
                ("@ngayUong", targetDate),
                ("@loiNhan", string.IsNullOrWhiteSpace(loiNhan) ? null : loiNhan),
                ("@hinhAnh", string.IsNullOrWhiteSpace(hinhAnhThuoc) ? null : hinhAnhThuoc),
                ("@baoQuan", string.IsNullOrWhiteSpace(baoQuan) ? "Nhiệt độ phòng" : baoQuan));

            return StatusCode(201, rows.FirstOrDefault());
        }

        [HttpPatch("api/SucKhoe/medications")]
        [HttpPatch("api/medications")]
        public async Task<IActionResult> PatchMedication([FromBody] JsonElement body, CancellationToken ct)
        {
            string GetStr(string prop) =>
                body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

            var idStr = GetStr("id");
            var trangThai = GetStr("trangThai");
            var gioUongThucTe = GetStr("gioUongThucTe");
            var giaoVienXacNhan = GetStr("giaoVienXacNhan");
            var ghiChuGiaoVien = GetStr("ghiChuGiaoVien");

            if (!Guid.TryParse(idStr, out var idGuid) || string.IsNullOrWhiteSpace(trangThai))
                return BadRequest(new { error = "Thiếu mã đơn thuốc hoặc trạng thái mới." });

            var rows = await QueryRowsAsync(@"
                UPDATE ""DonDanThuoc""
                SET 
                    ""TrangThai"" = @tt,
                    ""GioUongThucTe"" = COALESCE(@gio, ""GioUongThucTe""),
                    ""GiaoVienXacNhan"" = COALESCE(@gv, ""GiaoVienXacNhan""),
                    ""GhiChuGiaoVien"" = COALESCE(@gc, ""GhiChuGiaoVien""),
                    ""UpdatedAt"" = NOW()
                WHERE ""Id"" = @id
                RETURNING *
            ", ct,
                ("@tt", trangThai),
                ("@gio", string.IsNullOrWhiteSpace(gioUongThucTe) ? null : gioUongThucTe),
                ("@gv", string.IsNullOrWhiteSpace(giaoVienXacNhan) ? null : giaoVienXacNhan),
                ("@gc", string.IsNullOrWhiteSpace(ghiChuGiaoVien) ? null : ghiChuGiaoVien),
                ("@id", idGuid));

            if (rows.Count == 0)
                return NotFound(new { error = "Không tìm thấy đơn thuốc." });

            return Ok(rows[0]);
        }

        // ─────────────────────────────────────────────────────────────────────
        // 2. SPECIAL CONDITIONS (/api/SucKhoe/special-conditions & /api/special-conditions)
        // ─────────────────────────────────────────────────────────────────────

        [HttpGet("api/SucKhoe/special-conditions")]
        [HttpGet("api/special-conditions")]
        public async Task<IActionResult> GetSpecialConditions(
            [FromQuery] string? childId,
            [FromQuery] string? classId,
            CancellationToken ct)
        {
            var sql = @"
                SELECT 
                    b.*,
                    h.""TenHocSinh"",
                    h.""NgaySinh"",
                    h.""GioiTinh"",
                    h.""LopId"",
                    l.""TenLop""
                FROM ""BenhLyDacBiet"" b
                LEFT JOIN ""HocSinh"" h ON b.""HocSinhId"" = h.""Id""
                LEFT JOIN ""Lop"" l ON h.""LopId"" = l.""Id""
                WHERE 1=1
            ";

            var paramList = new List<(string, object?)>();

            if (!string.IsNullOrWhiteSpace(childId) && Guid.TryParse(childId, out var cGuid))
            {
                sql += @" AND b.""HocSinhId"" = @childId";
                paramList.Add(("@childId", cGuid));
            }

            if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var clsGuid))
            {
                sql += @" AND h.""LopId"" = @classId";
                paramList.Add(("@classId", clsGuid));
            }

            sql += @" ORDER BY b.""MucDoNguyHiem"" DESC, h.""TenHocSinh"" ASC";

            var rows = await QueryRowsAsync(sql, ct, paramList.ToArray());
            return Ok(rows);
        }

        [HttpPost("api/SucKhoe/special-conditions")]
        [HttpPost("api/special-conditions")]
        public async Task<IActionResult> SaveSpecialCondition([FromBody] JsonElement body, CancellationToken ct)
        {
            string GetStr(string prop) =>
                body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

            var idStr = GetStr("id");
            var hocSinhIdStr = GetStr("hocSinhId");
            var loaiBenh = GetStr("loaiBenh");
            var tenBenh = GetStr("tenBenh");
            var luuYVanDong = GetStr("luuYVanDong");
            var luuYAnUong = GetStr("luuYAnUong");
            var phacDoSoCuu = GetStr("phacDoSoCuu");
            var soDienThoaiKhanCap = GetStr("soDienThoaiKhanCap");
            var bacSiDieuTri = GetStr("bacSiDieuTri");
            var ghiChu = GetStr("ghiChu");

            int mucDo = 2;
            if (body.TryGetProperty("mucDoNguyHiem", out var md) && md.TryGetInt32(out var mdInt))
                mucDo = mdInt;

            if (!Guid.TryParse(hocSinhIdStr, out var hsGuid) || string.IsNullOrWhiteSpace(loaiBenh) || string.IsNullOrWhiteSpace(tenBenh))
            {
                return BadRequest(new { error = "Vui lòng điền đủ thông tin: Học sinh, Loại bệnh và Tên bệnh." });
            }

            if (Guid.TryParse(idStr, out var idGuid))
            {
                var updated = await QueryRowsAsync(@"
                    UPDATE ""BenhLyDacBiet""
                    SET
                        ""LoaiBenh"" = @loai,
                        ""TenBenh"" = @ten,
                        ""MucDoNguyHiem"" = @mucDo,
                        ""LuuYVanDong"" = @vd,
                        ""LuuYAnUong"" = @au,
                        ""PhacDoSoCuu"" = @sc,
                        ""SoDienThoaiKhanCap"" = @sdt,
                        ""BacSiDieuTri"" = @bs,
                        ""GhiChu"" = @gc,
                        ""UpdatedAt"" = NOW()
                    WHERE ""Id"" = @id
                    RETURNING *
                ", ct,
                    ("@loai", loaiBenh),
                    ("@ten", tenBenh),
                    ("@mucDo", mucDo),
                    ("@vd", string.IsNullOrWhiteSpace(luuYVanDong) ? null : luuYVanDong),
                    ("@au", string.IsNullOrWhiteSpace(luuYAnUong) ? null : luuYAnUong),
                    ("@sc", string.IsNullOrWhiteSpace(phacDoSoCuu) ? null : phacDoSoCuu),
                    ("@sdt", string.IsNullOrWhiteSpace(soDienThoaiKhanCap) ? null : soDienThoaiKhanCap),
                    ("@bs", string.IsNullOrWhiteSpace(bacSiDieuTri) ? null : bacSiDieuTri),
                    ("@gc", string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu),
                    ("@id", idGuid));

                return Ok(updated.FirstOrDefault());
            }
            else
            {
                var created = await QueryRowsAsync(@"
                    INSERT INTO ""BenhLyDacBiet"" (
                        ""HocSinhId"", ""LoaiBenh"", ""TenBenh"", ""MucDoNguyHiem"",
                        ""LuuYVanDong"", ""LuuYAnUong"", ""PhacDoSoCuu"",
                        ""SoDienThoaiKhanCap"", ""BacSiDieuTri"", ""GhiChu""
                    ) VALUES (
                        @hsId, @loai, @ten, @mucDo, @vd, @au, @sc, @sdt, @bs, @gc
                    ) RETURNING *
                ", ct,
                    ("@hsId", hsGuid),
                    ("@loai", loaiBenh),
                    ("@ten", tenBenh),
                    ("@mucDo", mucDo),
                    ("@vd", string.IsNullOrWhiteSpace(luuYVanDong) ? null : luuYVanDong),
                    ("@au", string.IsNullOrWhiteSpace(luuYAnUong) ? null : luuYAnUong),
                    ("@sc", string.IsNullOrWhiteSpace(phacDoSoCuu) ? null : phacDoSoCuu),
                    ("@sdt", string.IsNullOrWhiteSpace(soDienThoaiKhanCap) ? null : soDienThoaiKhanCap),
                    ("@bs", string.IsNullOrWhiteSpace(bacSiDieuTri) ? null : bacSiDieuTri),
                    ("@gc", string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu));

                return StatusCode(201, created.FirstOrDefault());
            }
        }

        [HttpDelete("api/SucKhoe/special-conditions")]
        [HttpDelete("api/special-conditions")]
        public async Task<IActionResult> DeleteSpecialCondition([FromQuery] string? id, CancellationToken ct)
        {
            if (!Guid.TryParse(id, out var idGuid))
                return BadRequest(new { error = "Thiếu mã bản ghi cần xóa." });

            await _db.Database.ExecuteSqlInterpolatedAsync($@"DELETE FROM ""BenhLyDacBiet"" WHERE ""Id"" = {idGuid}", ct);
            return Ok(new { success = true });
        }
    }
}
