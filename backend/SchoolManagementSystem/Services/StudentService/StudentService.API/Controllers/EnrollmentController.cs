using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentService.Infrastructure.Data;

namespace StudentService.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/students/enrollment")]
[Route("api/enrollment")]
public class EnrollmentController : ControllerBase
{
    private readonly StudentDbContext _db;

    public EnrollmentController(StudentDbContext db)
    {
        _db = db;
    }

    private async Task EnsureTableAsync(CancellationToken ct)
    {
        const string sql = @"
            CREATE TABLE IF NOT EXISTS ""EnrollmentApplications"" (
                ""Id"" text PRIMARY KEY,
                ""TenTre"" text,
                ""GioiTinh"" text,
                ""NgaySinh"" text,
                ""DanToc"" text,
                ""CanNang"" text,
                ""ChieuCao"" text,
                ""TienSuBenh"" text,
                ""ConThuMay"" text,
                ""TongSoCon"" text,
                ""NamHoc"" text,
                ""TenCha"" text,
                ""NamSinhCha"" text,
                ""TrinhDoCha"" text,
                ""NgheNghiepCha"" text,
                ""NoiLamViecCha"" text,
                ""DienThoaiCha"" text,
                ""TenMe"" text,
                ""NamSinhMe"" text,
                ""TrinhDoMe"" text,
                ""NgheNghiepMe"" text,
                ""NoiLamViecMe"" text,
                ""DienThoaiMe"" text,
                ""HoKhauThuongTru"" text,
                ""ChoOHienNay"" text,
                ""TenChuHo"" text,
                ""DienThoaiLienHe"" text,
                ""TrangThai"" text DEFAULT 'CHO_DUYET',
                ""KhoiMongMuon"" text,
                ""GhiChu"" text,
                ""KhaoSatDauVao"" jsonb,
                ""CreatedAt"" timestamp with time zone DEFAULT NOW(),
                ""UpdatedAt"" timestamp with time zone DEFAULT NOW()
            );";
        await _db.Database.ExecuteSqlRawAsync(sql, ct);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? q,
        [FromQuery] string? status,
        CancellationToken ct)
    {
        await EnsureTableAsync(ct);

        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        var conditions = new List<string>();

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var p = cmd.CreateParameter();
            p.ParameterName = "@status";
            p.Value = status;
            cmd.Parameters.Add(p);
            conditions.Add(@"""TrangThai"" = @status");
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var p = cmd.CreateParameter();
            p.ParameterName = "@q";
            p.Value = $"%{q.Trim()}%";
            cmd.Parameters.Add(p);
            conditions.Add(@"(""TenTre"" ILIKE @q OR ""TenCha"" ILIKE @q OR ""TenMe"" ILIKE @q OR ""DienThoaiLienHe"" ILIKE @q)");
        }

        var whereSql = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";
        cmd.CommandText = $@"SELECT * FROM ""EnrollmentApplications"" {whereSql} ORDER BY ""CreatedAt"" DESC";

        var list = new List<Dictionary<string, object?>>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var row = new Dictionary<string, object?>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                var col = reader.GetName(i);
                var camel = char.ToLowerInvariant(col[0]) + col[1..];
                var val = reader.IsDBNull(i) ? null : reader.GetValue(i);
                row[camel] = val;
            }
            if (row.TryGetValue("createdAt", out var created))
            {
                row["ngayDangKy"] = created;
            }
            list.Add(row);
        }

        return Ok(list);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] JsonElement body, CancellationToken ct)
    {
        await EnsureTableAsync(ct);

        string GetStr(string prop, string? fallbackProp = null)
        {
            if (body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null)
                return v.ToString();
            if (fallbackProp != null && body.TryGetProperty(fallbackProp, out var v2) && v2.ValueKind != JsonValueKind.Null)
                return v2.ToString();
            return string.Empty;
        }

        var tenTre = GetStr("tenTre", "TenTre");
        if (string.IsNullOrWhiteSpace(tenTre))
        {
            return BadRequest(new { message = "Vui lòng nhập họ tên của trẻ." });
        }

        var id = Guid.NewGuid().ToString();
        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO ""EnrollmentApplications"" (
                ""Id"", ""TenTre"", ""GioiTinh"", ""NgaySinh"", ""DanToc"", ""CanNang"", ""ChieuCao"",
                ""TienSuBenh"", ""ConThuMay"", ""TongSoCon"", ""NamHoc"",
                ""TenCha"", ""NamSinhCha"", ""TrinhDoCha"", ""NgheNghiepCha"", ""NoiLamViecCha"", ""DienThoaiCha"",
                ""TenMe"", ""NamSinhMe"", ""TrinhDoMe"", ""NgheNghiepMe"", ""NoiLamViecMe"", ""DienThoaiMe"",
                ""HoKhauThuongTru"", ""ChoOHienNay"", ""TenChuHo"", ""DienThoaiLienHe"",
                ""TrangThai"", ""KhoiMongMuon"", ""GhiChu"", ""KhaoSatDauVao"", ""CreatedAt"", ""UpdatedAt""
            ) VALUES (
                @Id, @TenTre, @GioiTinh, @NgaySinh, @DanToc, @CanNang, @ChieuCao,
                @TienSuBenh, @ConThuMay, @TongSoCon, @NamHoc,
                @TenCha, @NamSinhCha, @TrinhDoCha, @NgheNghiepCha, @NoiLamViecCha, @DienThoaiCha,
                @TenMe, @NamSinhMe, @TrinhDoMe, @NgheNghiepMe, @NoiLamViecMe, @DienThoaiMe,
                @HoKhauThuongTru, @ChoOHienNay, @TenChuHo, @DienThoaiLienHe,
                'CHO_DUYET', @KhoiMongMuon, @GhiChu, CAST(@KhaoSatDauVao AS jsonb), NOW(), NOW()
            )";

        void AddParam(string name, string val)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = string.IsNullOrEmpty(val) ? DBNull.Value : val;
            cmd.Parameters.Add(p);
        }

        AddParam("@Id", id);
        AddParam("@TenTre", tenTre);
        AddParam("@GioiTinh", GetStr("gioiTinh", "GioiTinh"));
        AddParam("@NgaySinh", GetStr("ngaySinh", "NgaySinh"));
        AddParam("@DanToc", GetStr("danToc", "DanToc"));
        AddParam("@CanNang", GetStr("canNang", "CanNang"));
        AddParam("@ChieuCao", GetStr("chieuCao", "ChieuCao"));
        AddParam("@TienSuBenh", GetStr("tienSuBenh", "TienSuBenh"));
        AddParam("@ConThuMay", GetStr("conThuMay", "ConThuMay"));
        AddParam("@TongSoCon", GetStr("tongSoCon", "TongSoCon"));
        AddParam("@NamHoc", GetStr("namHoc", "NamHoc"));
        AddParam("@TenCha", GetStr("tenCha", "TenCha"));
        AddParam("@NamSinhCha", GetStr("namSinhCha", "NamSinhCha"));
        AddParam("@TrinhDoCha", GetStr("trinhDoCha", "TrinhDoCha"));
        AddParam("@NgheNghiepCha", GetStr("ngheNghiepCha", "NgheNghiepCha"));
        AddParam("@NoiLamViecCha", GetStr("noiLamViecCha", "NoiLamViecCha"));
        AddParam("@DienThoaiCha", GetStr("dienThoaiCha", "DienThoaiCha"));
        AddParam("@TenMe", GetStr("tenMe", "TenMe"));
        AddParam("@NamSinhMe", GetStr("namSinhMe", "NamSinhMe"));
        AddParam("@TrinhDoMe", GetStr("trinhDoMe", "TrinhDoMe"));
        AddParam("@NgheNghiepMe", GetStr("ngheNghiepMe", "NgheNghiepMe"));
        AddParam("@NoiLamViecMe", GetStr("noiLamViecMe", "NoiLamViecMe"));
        AddParam("@DienThoaiMe", GetStr("dienThoaiMe", "DienThoaiMe"));
        AddParam("@HoKhauThuongTru", GetStr("hoKhauThuongTru", "HoKhauThuongTru"));
        AddParam("@ChoOHienNay", GetStr("choOHienNay", "ChoOHienNay"));
        AddParam("@TenChuHo", GetStr("tenChuHo", "TenChuHo"));
        AddParam("@DienThoaiLienHe", GetStr("dienThoaiLienHe", "DienThoaiLienHe"));
        AddParam("@KhoiMongMuon", GetStr("khoiMongMuon", "KhoiMongMuon"));
        AddParam("@GhiChu", GetStr("ghiChu", "GhiChu"));

        string? khaoSatJson = null;
        if (body.TryGetProperty("khaoSatDauVao", out var ksProp) && ksProp.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
        {
            khaoSatJson = ksProp.GetRawText();
        }
        else if (body.TryGetProperty("KhaoSatDauVao", out var ksProp2) && ksProp2.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
        {
            khaoSatJson = ksProp2.GetRawText();
        }
        AddParam("@KhaoSatDauVao", khaoSatJson ?? "");

        await cmd.ExecuteNonQueryAsync(ct);

        return Ok(new
        {
            success = true,
            id,
            message = "Nộp đơn xin nhập học thành công vào cơ sở dữ liệu PostgreSQL."
        });
    }

    public sealed class BatchUpdateEnrollmentRequest
    {
        public List<string> Ids { get; set; } = new();
        public string? Action { get; set; }
        public string? TargetStatus { get; set; }
        public string? ClassId { get; set; }
    }

    [HttpPut]
    public async Task<IActionResult> UpdateStatus([FromBody] BatchUpdateEnrollmentRequest req, CancellationToken ct)
    {
        if (req.Ids == null || req.Ids.Count == 0)
            return BadRequest(new { message = "Danh sách ID không hợp lệ" });

        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        if (string.Equals(req.Action, "DELETE", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var id in req.Ids)
            {
                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $@"DELETE FROM ""EnrollmentApplications"" WHERE ""Id"" = {id}", ct);
            }
            return Ok(new { success = true, count = req.Ids.Count, message = "Đã xóa hồ sơ tuyển sinh khỏi CSDL." });
        }

        var newStatus = !string.IsNullOrWhiteSpace(req.TargetStatus)
            ? req.TargetStatus
            : (string.Equals(req.Action, "APPROVE", StringComparison.OrdinalIgnoreCase) ? "DA_DUYET" : "TU_CHOI");

        foreach (var id in req.Ids)
        {
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $@"UPDATE ""EnrollmentApplications"" SET ""TrangThai"" = {newStatus}, ""UpdatedAt"" = NOW() WHERE ""Id"" = {id}", ct);
        }

        return Ok(new { success = true, count = req.Ids.Count, message = "Cập nhật trạng thái hồ sơ tuyển sinh thành công." });
    }

    [HttpDelete]
    public async Task<IActionResult> Delete([FromQuery] string? id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(id))
            return BadRequest(new { message = "Thiếu ID hồ sơ" });

        await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"DELETE FROM ""EnrollmentApplications"" WHERE ""Id"" = {id}", ct);

        return Ok(new { success = true, message = "Đã xóa hồ sơ tuyển sinh khỏi CSDL." });
    }
}
