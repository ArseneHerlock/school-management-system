using System.Data;
using System.Text.Json;
using AttendanceService.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AttendanceService.API.Controllers;

[ApiController]
[AllowAnonymous]
public class AttendanceExtendedController : ControllerBase
{
    private readonly AttendanceDbContext _dbContext;

    public AttendanceExtendedController(AttendanceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private async Task<List<Dictionary<string, object?>>> QueryRowsAsync(
        string sql,
        CancellationToken ct,
        params (string Name, object? Value)[] parameters)
    {
        var conn = _dbContext.Database.GetDbConnection();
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
            var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < reader.FieldCount; i++)
            {
                dict[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }
            rows.Add(dict);
        }
        return rows;
    }

    private async Task<int> ExecuteAsync(
        string sql,
        CancellationToken ct,
        params (string Name, object? Value)[] parameters)
    {
        var conn = _dbContext.Database.GetDbConnection();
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
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 1. EDGE CASES (/api/DiemDanh/edge-cases & /api/attendance/edge-cases)
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet("api/DiemDanh/edge-cases")]
    [HttpGet("api/attendance/edge-cases")]
    public async Task<IActionResult> GetEdgeCases(
        [FromQuery] string? date,
        [FromQuery] string? classId,
        CancellationToken ct)
    {
        var targetDate = string.IsNullOrWhiteSpace(date)
            ? DateTime.UtcNow.ToString("yyyy-MM-dd")
            : date[..Math.Min(10, date.Length)];

        var sql = @"
            SELECT 
                d.""Id"",
                d.""HocSinhId"",
                d.""Ngay"",
                d.""TrangThai"",
                d.""GioDen""::text as ""GioDen"",
                d.""GioVe""::text as ""GioVe"",
                d.""GhiChu"",
                d.""NguoiDon"",
                d.""LyDoVeSom"",
                d.""CoAnTrua"",
                d.""IsLocked""
            FROM ""DiemDanh"" d
            LEFT JOIN ""HocSinh"" h ON d.""HocSinhId"" = h.""Id""
            WHERE DATE(d.""Ngay"") = DATE(@date::date)
        ";

        var paramList = new List<(string, object?)> { ("@date", targetDate) };
        if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var cid))
        {
            sql += @" AND h.""LopId"" = @classId";
            paramList.Add(("@classId", cid));
        }

        var rows = await QueryRowsAsync(sql, ct, paramList.ToArray());
        var isLocked = rows.Count > 0 && rows.Any(r => r.TryGetValue("IsLocked", out var lk) && lk is bool b && b);

        return Ok(new
        {
            date = targetDate,
            isLocked,
            records = rows
        });
    }

    [HttpPost("api/DiemDanh/edge-cases")]
    [HttpPost("api/attendance/edge-cases")]
    public async Task<IActionResult> PostEdgeCases([FromBody] JsonElement body, CancellationToken ct)
    {
        string GetStr(string prop) =>
            body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

        var action = GetStr("action");
        var hocSinhIdStr = GetStr("hocSinhId");
        var dateStr = GetStr("date");
        var time = GetStr("time");
        var nguoiDon = GetStr("nguoiDon");
        var lyDoVeSom = GetStr("lyDoVeSom");
        var ghiChu = GetStr("ghiChu");
        var classIdStr = GetStr("classId");
        var coAnTrua = body.TryGetProperty("coAnTrua", out var cat) && cat.ValueKind == JsonValueKind.True;

        var targetDate = !string.IsNullOrWhiteSpace(dateStr) && dateStr.Length >= 10
            ? dateStr[..10]
            : DateTime.UtcNow.ToString("yyyy-MM-dd");

        if (action == "LATE_ARRIVAL")
        {
            if (!Guid.TryParse(hocSinhIdStr, out var hsId))
                return BadRequest(new { error = "Thiếu mã học sinh hợp lệ." });

            var noteText = $"[ĐẾN MUỘN {time}] Suất ăn trưa: {(coAnTrua ? "Có đăng ký ăn" : "Đã ăn ở nhà")}. {(string.IsNullOrWhiteSpace(ghiChu) ? "" : "Ghi chú: " + ghiChu)}";

            var existing = await QueryRowsAsync(
                @"SELECT ""Id"" FROM ""DiemDanh"" WHERE ""HocSinhId"" = @hsId AND DATE(""Ngay"") = DATE(@dt::date)",
                ct, ("@hsId", hsId), ("@dt", targetDate));

            if (existing.Count > 0)
            {
                await ExecuteAsync(
                    @"UPDATE ""DiemDanh"" SET ""TrangThai"" = 'Đi muộn', ""CoAnTrua"" = @coAnTrua, ""GhiChu"" = @note WHERE ""Id"" = @id",
                    ct, ("@coAnTrua", coAnTrua), ("@note", noteText), ("@id", existing[0]["Id"]));
            }
            else
            {
                await ExecuteAsync(
                    @"INSERT INTO ""DiemDanh"" (""Id"", ""HocSinhId"", ""Ngay"", ""TrangThai"", ""CoAnTrua"", ""GhiChu"") VALUES (gen_random_uuid(), @hsId, @dt::timestamptz, 'Đi muộn', @coAnTrua, @note)",
                    ct, ("@hsId", hsId), ("@dt", $"{targetDate}T00:00:00Z"), ("@coAnTrua", coAnTrua), ("@note", noteText));
            }

            return Ok(new { success = true, message = "Đã tiếp nhận trẻ đến muộn thành công." });
        }

        if (action == "EARLY_PICKUP")
        {
            if (!Guid.TryParse(hocSinhIdStr, out var hsId) || string.IsNullOrWhiteSpace(nguoiDon))
                return BadRequest(new { error = "Thiếu mã học sinh hoặc thông tin người đón." });

            var noteText = $"[VỀ SỚM {time}] Người đón: {nguoiDon}. Lý do: {(string.IsNullOrWhiteSpace(lyDoVeSom) ? "Việc gia đình" : lyDoVeSom)}. {(string.IsNullOrWhiteSpace(ghiChu) ? "" : "Tình trạng: " + ghiChu)}";

            var existing = await QueryRowsAsync(
                @"SELECT ""Id"" FROM ""DiemDanh"" WHERE ""HocSinhId"" = @hsId AND DATE(""Ngay"") = DATE(@dt::date)",
                ct, ("@hsId", hsId), ("@dt", targetDate));

            if (existing.Count > 0)
            {
                await ExecuteAsync(
                    @"UPDATE ""DiemDanh"" SET ""TrangThai"" = 'Về sớm', ""NguoiDon"" = @nguoiDon, ""LyDoVeSom"" = @lyDo, ""GhiChu"" = @note WHERE ""Id"" = @id",
                    ct,
                    ("@nguoiDon", nguoiDon),
                    ("@lyDo", string.IsNullOrWhiteSpace(lyDoVeSom) ? null : lyDoVeSom),
                    ("@note", noteText),
                    ("@id", existing[0]["Id"]));
            }
            else
            {
                await ExecuteAsync(
                    @"INSERT INTO ""DiemDanh"" (""Id"", ""HocSinhId"", ""Ngay"", ""TrangThai"", ""NguoiDon"", ""LyDoVeSom"", ""GhiChu"") VALUES (gen_random_uuid(), @hsId, @dt::timestamptz, 'Về sớm', @nguoiDon, @lyDo, @note)",
                    ct,
                    ("@hsId", hsId),
                    ("@dt", $"{targetDate}T00:00:00Z"),
                    ("@nguoiDon", nguoiDon),
                    ("@lyDo", string.IsNullOrWhiteSpace(lyDoVeSom) ? null : lyDoVeSom),
                    ("@note", noteText));
            }

            return Ok(new { success = true, message = "Đã ghi nhận trẻ về sớm thành công." });
        }

        if (action == "LOCK_DAY")
        {
            if (!string.IsNullOrWhiteSpace(classIdStr) && Guid.TryParse(classIdStr, out var cid))
            {
                await ExecuteAsync(
                    @"UPDATE ""DiemDanh"" SET ""IsLocked"" = TRUE WHERE DATE(""Ngay"") = DATE(@dt::date) AND ""HocSinhId"" IN (SELECT ""Id"" FROM ""HocSinh"" WHERE ""LopId"" = @cid)",
                    ct, ("@dt", targetDate), ("@cid", cid));
            }
            else
            {
                await ExecuteAsync(
                    @"UPDATE ""DiemDanh"" SET ""IsLocked"" = TRUE WHERE DATE(""Ngay"") = DATE(@dt::date)",
                    ct, ("@dt", targetDate));
            }

            return Ok(new { success = true, message = "Đã chốt sổ điểm danh lớp thành công." });
        }

        return BadRequest(new { error = "Hành động không hợp lệ." });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 2. PICKUP (/api/DiemDanh/pickup & /api/pickup)
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet("api/DiemDanh/pickup")]
    [HttpGet("api/pickup")]
    public async Task<IActionResult> GetPickup(
        [FromQuery] string? childId,
        [FromQuery] string? classId,
        [FromQuery] string? date,
        CancellationToken ct)
    {
        var dateStr = string.IsNullOrWhiteSpace(date)
            ? DateTime.UtcNow.ToString("yyyy-MM-dd")
            : date[..Math.Min(10, date.Length)];

        if (!string.IsNullOrWhiteSpace(childId) && Guid.TryParse(childId, out var cGuid))
        {
            var childInfo = await QueryRowsAsync(
                @"SELECT ""Id"", ""TenHocSinh"", ""GioiTinh"", ""NgaySinh"", ""LopId"" FROM ""HocSinh"" WHERE ""Id"" = @cid",
                ct, ("@cid", cGuid));

            var legalParents = await QueryRowsAsync(@"
                SELECT 
                    ph.""Id"" as ""ParentId"",
                    ph.""HoTen"" as ""FullName"",
                    COALESCE(phs.""QuanHe"", ph.""MoiQuanHe"", 'Phụ huynh') as ""Relationship"",
                    ph.""SoDienThoai"" as ""PhoneNumber"",
                    ph.""CCCD"" as ""IdCardNumber"",
                    ph.""Avatar"" as ""PhotoUrl"",
                    phs.""LaLienHeChinh"" as ""IsDefault"",
                    true as ""IsOfficialParent""
                FROM ""PhuHuynh_HocSinh"" phs
                JOIN ""PhuHuynh"" ph ON phs.""PhuHuynhId"" = ph.""Id""
                WHERE phs.""HocSinhId"" = @cid
                ORDER BY phs.""LaLienHeChinh"" DESC, ph.""HoTen"" ASC
            ", ct, ("@cid", cGuid));

            var extraPersons = await QueryRowsAsync(@"
                SELECT 
                    ""Id"", ""FullName"", ""Relationship"", ""PhoneNumber"", ""IdCardNumber"",
                    ""PhotoUrl"", ""IsDefault"", ""Notes"", false as ""IsOfficialParent""
                FROM ""AuthorizedPickups"" 
                WHERE ""ChildId"" = @cid AND ""IsActive"" = true
                ORDER BY ""IsDefault"" DESC, ""CreatedAt"" ASC
            ", ct, ("@cid", cGuid));

            var dailyAuths = await QueryRowsAsync(@"
                SELECT * FROM ""DailyPickupAuthorizations""
                WHERE ""ChildId"" = @cid AND ""PickupDate""::date = @dt::date
                ORDER BY ""CreatedAt"" DESC
            ", ct, ("@cid", cGuid), ("@dt", dateStr));

            var recentPickups = await QueryRowsAsync(@"
                SELECT 
                    ""Id"", ""Ngay"", ""GioVe""::text as ""GioVe"", ""NguoiDon"", ""TrangThai"", ""LyDoVeSom"", ""GhiChu""
                FROM ""DiemDanh""
                WHERE ""HocSinhId"" = @cid AND (""GioVe"" IS NOT NULL OR ""NguoiDon"" IS NOT NULL)
                ORDER BY ""Ngay"" DESC
                LIMIT 15
            ", ct, ("@cid", cGuid));

            var allAuthorized = new List<Dictionary<string, object?>>();
            allAuthorized.AddRange(legalParents);
            allAuthorized.AddRange(extraPersons);

            return Ok(new
            {
                childId,
                childName = childInfo.Count > 0 ? childInfo[0]["TenHocSinh"] : "",
                date = dateStr,
                authorizedPersons = allAuthorized,
                todayAuthorization = dailyAuths.Count > 0 ? dailyAuths[0] : null,
                recentPickups
            });
        }

        if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var clsGuid))
        {
            var students = await QueryRowsAsync(@"
                SELECT ""Id"", ""TenHocSinh"", ""GioiTinh"", ""NgaySinh""
                FROM ""HocSinh""
                WHERE ""LopId"" = @clsId
                ORDER BY ""TenHocSinh"" ASC
            ", ct, ("@clsId", clsGuid));

            var todayDiemDanh = await QueryRowsAsync(@"
                SELECT 
                    ""Id"", ""HocSinhId"", ""Ngay"", ""TrangThai"", ""GioDen""::text as ""GioDen"", ""GioVe""::text as ""GioVe"", ""NguoiDon"", ""CoAnTrua"", ""GhiChu""
                FROM ""DiemDanh""
                WHERE ""Ngay""::date = @dt::date
            ", ct, ("@dt", dateStr));

            var allLegalParents = await QueryRowsAsync(@"
                SELECT 
                    phs.""HocSinhId"" as ""ChildId"",
                    ph.""Id"" as ""ParentId"",
                    ph.""HoTen"" as ""FullName"",
                    COALESCE(phs.""QuanHe"", ph.""MoiQuanHe"", 'Phụ huynh') as ""Relationship"",
                    ph.""SoDienThoai"" as ""PhoneNumber"",
                    ph.""CCCD"" as ""IdCardNumber"",
                    ph.""Avatar"" as ""PhotoUrl"",
                    phs.""LaLienHeChinh"" as ""IsDefault"",
                    true as ""IsOfficialParent""
                FROM ""PhuHuynh_HocSinh"" phs
                JOIN ""PhuHuynh"" ph ON phs.""PhuHuynhId"" = ph.""Id""
                JOIN ""HocSinh"" hs ON phs.""HocSinhId"" = hs.""Id""
                WHERE hs.""LopId"" = @clsId
                ORDER BY phs.""LaLienHeChinh"" DESC, ph.""HoTen"" ASC
            ", ct, ("@clsId", clsGuid));

            var allExtraPersons = await QueryRowsAsync(@"
                SELECT 
                    p.*, false as ""IsOfficialParent""
                FROM ""AuthorizedPickups"" p
                JOIN ""HocSinh"" hs ON p.""ChildId"" = hs.""Id""
                WHERE hs.""LopId"" = @clsId AND p.""IsActive"" = true
                ORDER BY p.""IsDefault"" DESC
            ", ct, ("@clsId", clsGuid));

            var todayAuths = await QueryRowsAsync(@"
                SELECT 
                    a.*, hs.""LopId""
                FROM ""DailyPickupAuthorizations"" a
                JOIN ""HocSinh"" hs ON a.""ChildId"" = hs.""Id""
                WHERE hs.""LopId"" = @clsId AND a.""PickupDate""::date = @dt::date
                ORDER BY a.""CreatedAt"" DESC
            ", ct, ("@clsId", clsGuid), ("@dt", dateStr));

            var classPickupList = students.Select(s =>
            {
                var sId = Convert.ToString(s["Id"]) ?? "";
                var dd = todayDiemDanh.FirstOrDefault(d => string.Equals(Convert.ToString(d["HocSinhId"]), sId, StringComparison.OrdinalIgnoreCase));
                var sParents = allLegalParents.Where(p => string.Equals(Convert.ToString(p["ChildId"]), sId, StringComparison.OrdinalIgnoreCase)).ToList();
                var sExtras = allExtraPersons.Where(p => string.Equals(Convert.ToString(p["ChildId"]), sId, StringComparison.OrdinalIgnoreCase)).ToList();
                var dailyAuth = todayAuths.FirstOrDefault(a => string.Equals(Convert.ToString(a["ChildId"]), sId, StringComparison.OrdinalIgnoreCase));

                var gioVe = dd != null && dd.TryGetValue("GioVe", out var gv) ? gv : null;
                var nguoiDon = dd != null && dd.TryGetValue("NguoiDon", out var nd) ? nd : null;
                var isPickedUp = dd != null && (gioVe != null || nguoiDon != null);

                var combinedPersons = new List<Dictionary<string, object?>>();
                combinedPersons.AddRange(sParents);
                combinedPersons.AddRange(sExtras);

                return new
                {
                    studentId = s["Id"],
                    studentName = s["TenHocSinh"],
                    gender = s["GioiTinh"],
                    dob = s["NgaySinh"],
                    attendanceStatus = dd != null && dd.TryGetValue("TrangThai", out var tt) && tt != null ? tt : "Chưa điểm danh",
                    isPickedUp,
                    pickupTime = gioVe,
                    pickedUpBy = nguoiDon,
                    pickupNote = dd != null && dd.TryGetValue("GhiChu", out var gc) ? gc : null,
                    authorizedPersons = combinedPersons,
                    todayAuthorization = dailyAuth
                };
            }).ToList();

            return Ok(new
            {
                classId,
                date = dateStr,
                totalStudents = students.Count,
                pickedUpCount = classPickupList.Count(c => c.isPickedUp),
                students = classPickupList
            });
        }

        return BadRequest(new { error = "Thiếu tham số childId hoặc classId" });
    }

    [HttpPost("api/DiemDanh/pickup")]
    [HttpPost("api/pickup")]
    public async Task<IActionResult> PostPickup([FromBody] JsonElement body, CancellationToken ct)
    {
        string GetStr(string prop) =>
            body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

        var action = GetStr("action");

        if (action == "CREATE_PERSON")
        {
            var childIdStr = GetStr("childId");
            var fullName = GetStr("fullName").Trim();
            var relationship = GetStr("relationship").Trim();
            var phoneNumber = GetStr("phoneNumber").Trim();
            var idCardNumber = GetStr("idCardNumber").Trim();
            var photoUrl = GetStr("photoUrl");
            var notes = GetStr("notes");
            var isDefault = body.TryGetProperty("isDefault", out var idf) && idf.ValueKind == JsonValueKind.True;

            if (!Guid.TryParse(childIdStr, out var cGuid) || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(relationship))
            {
                return BadRequest(new { error = "Vui lòng điền đủ họ tên và mối quan hệ của người đón." });
            }

            if (isDefault)
            {
                await ExecuteAsync(@"UPDATE ""AuthorizedPickups"" SET ""IsDefault"" = false WHERE ""ChildId"" = @cid", ct, ("@cid", cGuid));
            }

            var inserted = await QueryRowsAsync(@"
                INSERT INTO ""AuthorizedPickups"" (
                    ""ChildId"", ""FullName"", ""Relationship"", ""PhoneNumber"",
                    ""IdCardNumber"", ""PhotoUrl"", ""IsDefault"", ""Notes""
                ) VALUES (@cid, @fn, @rel, @phone, @idcard, @photo, @def, @notes)
                RETURNING *
            ", ct,
                ("@cid", cGuid),
                ("@fn", fullName),
                ("@rel", relationship),
                ("@phone", string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber),
                ("@idcard", string.IsNullOrWhiteSpace(idCardNumber) ? null : idCardNumber),
                ("@photo", string.IsNullOrWhiteSpace(photoUrl) ? null : photoUrl),
                ("@def", isDefault),
                ("@notes", string.IsNullOrWhiteSpace(notes) ? null : notes));

            return Ok(new
            {
                success = true,
                message = $"Đã thêm {relationship} {fullName} vào danh sách người được phép đón bé an toàn.",
                person = inserted.FirstOrDefault()
            });
        }

        if (action == "DAILY_AUTHORIZATION")
        {
            var childIdStr = GetStr("childId");
            var pickupDate = GetStr("pickupDate");
            var pickupPersonName = GetStr("pickupPersonName").Trim();
            var relationship = GetStr("relationship").Trim();
            var phoneNumber = GetStr("phoneNumber").Trim();
            var idCardNumber = GetStr("idCardNumber").Trim();
            var photoUrl = GetStr("photoUrl");
            var expectedTime = GetStr("expectedTime");
            var parentNote = GetStr("parentNote");

            if (!Guid.TryParse(childIdStr, out var cGuid) || string.IsNullOrWhiteSpace(pickupPersonName) || string.IsNullOrWhiteSpace(relationship))
            {
                return BadRequest(new { error = "Vui lòng điền thông tin người được ủy quyền đón hôm nay." });
            }

            var targetDate = !string.IsNullOrWhiteSpace(pickupDate) && pickupDate.Length >= 10
                ? pickupDate[..10]
                : DateTime.UtcNow.ToString("yyyy-MM-dd");

            var inserted = await QueryRowsAsync(@"
                INSERT INTO ""DailyPickupAuthorizations"" (
                    ""ChildId"", ""PickupDate"", ""PickupPersonName"", ""Relationship"",
                    ""PhoneNumber"", ""IdCardNumber"", ""PhotoUrl"", ""ExpectedTime"", ""ParentNote"", ""Status""
                ) VALUES (@cid, @dt::date, @fn, @rel, @phone, @idcard, @photo, @exp, @note, 'CHO_DON')
                RETURNING *
            ", ct,
                ("@cid", cGuid),
                ("@dt", targetDate),
                ("@fn", pickupPersonName),
                ("@rel", relationship),
                ("@phone", string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber),
                ("@idcard", string.IsNullOrWhiteSpace(idCardNumber) ? null : idCardNumber),
                ("@photo", string.IsNullOrWhiteSpace(photoUrl) ? null : photoUrl),
                ("@exp", string.IsNullOrWhiteSpace(expectedTime) ? null : expectedTime),
                ("@note", string.IsNullOrWhiteSpace(parentNote) ? null : parentNote));

            return Ok(new
            {
                success = true,
                message = "Đã gửi giấy ủy quyền đón bé đến giáo viên chủ nhiệm thành công.",
                authorization = inserted.FirstOrDefault()
            });
        }

        if (action == "CONFIRM_PICKUP")
        {
            var childIdStr = GetStr("childId");
            var pickupPersonName = GetStr("pickupPersonName").Trim();
            var teacherName = GetStr("teacherName");
            var note = GetStr("note");

            if (!Guid.TryParse(childIdStr, out var cGuid) || string.IsNullOrWhiteSpace(pickupPersonName))
            {
                return BadRequest(new { error = "Vui lòng cung cấp mã học sinh và tên người đón." });
            }

            var todayStr = DateTime.UtcNow.ToString("yyyy-MM-dd");
            var nowLocal = DateTime.UtcNow.AddHours(7);
            var timeString = $"{nowLocal:HH:mm}";
            var noteText = !string.IsNullOrWhiteSpace(note) ? $"Trả trẻ: {note}" : "Đã bàn giao trẻ an toàn";

            var existingDiemDanh = await QueryRowsAsync(
                @"SELECT ""Id"", ""TrangThai"" FROM ""DiemDanh"" WHERE ""HocSinhId"" = @cid AND ""Ngay""::date = @dt::date",
                ct, ("@cid", cGuid), ("@dt", todayStr));

            if (existingDiemDanh.Count > 0)
            {
                await ExecuteAsync(@"
                    UPDATE ""DiemDanh""
                    SET 
                        ""GioVe"" = @time::interval,
                        ""NguoiDon"" = @person,
                        ""TrangThai"" = CASE WHEN ""TrangThai"" LIKE '%Vắng%' THEN 'Có mặt' ELSE ""TrangThai"" END,
                        ""GhiChu"" = COALESCE(""GhiChu"" || ' | ', '') || @note
                    WHERE ""Id"" = @id
                ", ct, ("@time", timeString), ("@person", pickupPersonName), ("@note", noteText), ("@id", existingDiemDanh[0]["Id"]));
            }
            else
            {
                await ExecuteAsync(@"
                    INSERT INTO ""DiemDanh"" (
                        ""Id"", ""HocSinhId"", ""Ngay"", ""TrangThai"", ""GioVe"", ""NguoiDon"", ""CoAnTrua"", ""GhiChu""
                    ) VALUES (gen_random_uuid(), @cid, @dt::timestamptz, 'Có mặt', @time::interval, @person, true, @note)
                ", ct, ("@cid", cGuid), ("@dt", $"{todayStr}T00:00:00Z"), ("@time", timeString), ("@person", pickupPersonName), ("@note", noteText));
            }

            await ExecuteAsync(@"
                UPDATE ""DailyPickupAuthorizations""
                SET 
                    ""Status"" = 'DA_DON',
                    ""ActualPickupTime"" = NOW(),
                    ""TeacherConfirmedBy"" = @teacher
                WHERE ""ChildId"" = @cid AND ""PickupDate""::date = @dt::date
            ", ct,
                ("@teacher", string.IsNullOrWhiteSpace(teacherName) ? "Giáo viên phụ trách" : teacherName),
                ("@cid", cGuid),
                ("@dt", todayStr));

            return Ok(new
            {
                success = true,
                message = $"Đã xác thực và bàn giao bé thành công cho {pickupPersonName}. Hệ thống đã tự động đồng bộ vào sổ điểm danh buổi chiều!",
                pickupTime = timeString,
                pickedUpBy = pickupPersonName
            });
        }

        if (action == "CANCEL_PICKUP")
        {
            var childIdStr = GetStr("childId");
            if (!Guid.TryParse(childIdStr, out var cGuid))
                return BadRequest(new { error = "Thiếu mã học sinh hợp lệ." });

            var todayStr = DateTime.UtcNow.ToString("yyyy-MM-dd");

            await ExecuteAsync(@"
                UPDATE ""DiemDanh""
                SET ""GioVe"" = NULL, ""NguoiDon"" = NULL
                WHERE ""HocSinhId"" = @cid AND ""Ngay""::date = @dt::date
            ", ct, ("@cid", cGuid), ("@dt", todayStr));

            await ExecuteAsync(@"
                UPDATE ""DailyPickupAuthorizations""
                SET ""Status"" = 'CHO_DON', ""ActualPickupTime"" = NULL, ""TeacherConfirmedBy"" = NULL
                WHERE ""ChildId"" = @cid AND ""PickupDate""::date = @dt::date
            ", ct, ("@cid", cGuid), ("@dt", todayStr));

            return Ok(new
            {
                success = true,
                message = "Đã hoàn tác trạng thái đón bé, chuyển về Chờ đón."
            });
        }

        return BadRequest(new { error = "Hành động không hợp lệ" });
    }

    [HttpDelete("api/DiemDanh/pickup")]
    [HttpDelete("api/pickup")]
    public async Task<IActionResult> DeletePickup([FromQuery] string? id, CancellationToken ct)
    {
        if (!Guid.TryParse(id, out var pGuid))
            return BadRequest(new { error = "Thiếu mã người đón hợp lệ." });

        await ExecuteAsync(@"UPDATE ""AuthorizedPickups"" SET ""IsActive"" = false WHERE ""Id"" = @id", ct, ("@id", pGuid));

        return Ok(new { success = true, message = "Đã xóa người đón thành công." });
    }
}
