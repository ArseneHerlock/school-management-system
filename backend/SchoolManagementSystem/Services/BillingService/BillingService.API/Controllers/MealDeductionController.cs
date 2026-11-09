using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using BillingService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BillingService.API.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class MealDeductionController(BillingDbContext db) : ControllerBase
{
    private const decimal DailyMealRate = 45000m;
    private const decimal StandardMonthlyMealFee = 900000m;

    private async Task<List<Dictionary<string, object?>>> QueryRowsAsync(
        string sql,
        CancellationToken ct,
        params (string Name, object? Value)[] parameters)
    {
        var conn = db.Database.GetDbConnection();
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

    private async Task<int> ExecuteAsync(
        string sql,
        CancellationToken ct,
        params (string Name, object? Value)[] parameters)
    {
        var conn = db.Database.GetDbConnection();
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

    [HttpGet("api/billing/fees-catalog")]
    public async Task<IActionResult> GetFeesCatalog(CancellationToken ct)
    {
        var rows = await QueryRowsAsync(@"
            SELECT ""Id"", ""Name"", ""Description"", ""ChargeType"", ""Amount"", ""Unit"", ""SchoolYear"", ""IsActive""
            FROM ""fees""
            WHERE ""IsActive"" = true
            ORDER BY ""Amount"" DESC
        ", ct);
        return Ok(rows);
    }

    [HttpGet("api/billing/invoices/{id:guid}/items")]
    public async Task<IActionResult> GetInvoiceItems(Guid id, CancellationToken ct)
    {
        var rows = await QueryRowsAsync(@"
            SELECT it.""Id"", it.""InvoiceId"", it.""FeeId"", it.""Description"", it.""Quantity"", it.""UnitPrice"", f.""ChargeType""
            FROM ""invoice_items"" it
            LEFT JOIN ""fees"" f ON it.""FeeId"" = f.""Id""
            WHERE it.""InvoiceId"" = @id
            ORDER BY it.""UnitPrice"" DESC
        ", ct, ("@id", id));
        return Ok(rows);
    }

    [HttpGet("api/billing/meal-deduction")]
    [HttpGet("api/tuition/meal-deduction")]
    public async Task<IActionResult> GetMealDeduction(
        [FromQuery] string? childId,
        [FromQuery] string? classId,
        [FromQuery] int? month,
        [FromQuery] int? year,
        CancellationToken ct)
    {
        var m = month is >= 1 and <= 12 ? month.Value : DateTime.UtcNow.Month;
        var y = year is >= 2000 ? year.Value : DateTime.UtcNow.Year;

        if (!string.IsNullOrWhiteSpace(childId) && Guid.TryParse(childId, out var cGuid))
        {
            var attendanceRows = await QueryRowsAsync(@"
                SELECT 
                    ""Id"", ""Ngay"", ""TrangThai"", ""CoAnTrua"", ""GhiChu"", ""LyDoVeSom""
                FROM ""DiemDanh""
                WHERE ""HocSinhId"" = @cid
                  AND EXTRACT(MONTH FROM ""Ngay"") = @m
                  AND EXTRACT(YEAR FROM ""Ngay"") = @y
                ORDER BY ""Ngay"" ASC
            ", ct, ("@cid", cGuid), ("@m", m), ("@y", y));

            List<Dictionary<string, object?>> approvedLeaves;
            try
            {
                approvedLeaves = await QueryRowsAsync(@"
                    SELECT * FROM ""LeaveRequests""
                    WHERE ""ChildId"" = @cid 
                      AND ""Status"" = 1
                      AND (EXTRACT(MONTH FROM ""FromDate"") = @m OR EXTRACT(MONTH FROM ""ToDate"") = @m)
                ", ct, ("@cid", cGuid), ("@m", m));
            }
            catch
            {
                approvedLeaves = new List<Dictionary<string, object?>>();
            }

            var absentDaysList = attendanceRows.Where(r =>
            {
                var tt = Convert.ToString(r.GetValueOrDefault("TrangThai")) ?? "";
                var isAbsent = tt.Contains("Vắng", StringComparison.OrdinalIgnoreCase) || string.Equals(tt, "Nghỉ", StringComparison.OrdinalIgnoreCase);
                var coAn = r.GetValueOrDefault("CoAnTrua");
                var noLunch = coAn is bool b && !b;
                return isAbsent || noLunch;
            }).ToList();

            var absentCount = absentDaysList.Count;
            var deductionAmount = absentCount * DailyMealRate;
            var finalMealFee = Math.Max(0m, StandardMonthlyMealFee - deductionAmount);

            return Ok(new
            {
                childId,
                month = m,
                year = y,
                dailyRate = DailyMealRate,
                standardFee = StandardMonthlyMealFee,
                absentDaysCount = absentCount,
                deductionAmount,
                finalMealFee,
                absentDetails = absentDaysList.Select(d => new
                {
                    date = d.GetValueOrDefault("Ngay"),
                    status = d.GetValueOrDefault("TrangThai"),
                    hadLunch = d.GetValueOrDefault("CoAnTrua"),
                    reason = d.GetValueOrDefault("LyDoVeSom") ?? d.GetValueOrDefault("GhiChu") ?? "Nghỉ học có phép",
                    refundAmount = DailyMealRate
                }).ToList(),
                approvedLeaves
            });
        }

        var studentsQuery = @"
            SELECT s.""Id"", s.""TenHocSinh"", s.""LopId"", l.""TenLop""
            FROM ""HocSinh"" s
            JOIN ""Lop"" l ON s.""LopId"" = l.""Id""
        ";
        var paramList = new List<(string, object?)>();
        if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var clsGuid))
        {
            studentsQuery += @" WHERE s.""LopId"" = @clsId";
            paramList.Add(("@clsId", clsGuid));
        }
        studentsQuery += @" ORDER BY l.""TenLop"" ASC, s.""TenHocSinh"" ASC";

        var students = await QueryRowsAsync(studentsQuery, ct, paramList.ToArray());

        var monthlyAttendance = await QueryRowsAsync(@"
            SELECT ""HocSinhId"", ""Ngay"", ""TrangThai"", ""CoAnTrua""
            FROM ""DiemDanh""
            WHERE EXTRACT(MONTH FROM ""Ngay"") = @m
              AND EXTRACT(YEAR FROM ""Ngay"") = @y
              AND (""TrangThai"" LIKE '%Vắng%' OR ""CoAnTrua"" = false)
        ", ct, ("@m", m), ("@y", y));

        List<Dictionary<string, object?>> existingAdjustments;
        try
        {
            existingAdjustments = await QueryRowsAsync(@"
                SELECT * FROM ""ChildMealAdjustments""
                WHERE ""Month"" = @m AND ""Year"" = @y
            ", ct, ("@m", m), ("@y", y));
        }
        catch
        {
            existingAdjustments = new List<Dictionary<string, object?>>();
        }

        var studentsSummary = students.Select(st =>
        {
            var stIdStr = Convert.ToString(st["Id"]) ?? "";
            var absences = monthlyAttendance.Where(a => string.Equals(Convert.ToString(a["HocSinhId"]), stIdStr, StringComparison.OrdinalIgnoreCase)).ToList();
            var absentDays = absences.Count;
            var deduction = absentDays * DailyMealRate;
            var netMealFee = Math.Max(0m, StandardMonthlyMealFee - deduction);
            var savedAdj = existingAdjustments.FirstOrDefault(ea => string.Equals(Convert.ToString(ea["ChildId"]), stIdStr, StringComparison.OrdinalIgnoreCase));

            return new
            {
                studentId = st["Id"],
                studentName = st["TenHocSinh"],
                classId = st["LopId"],
                className = st["TenLop"],
                absentDays,
                dailyRate = DailyMealRate,
                standardFee = StandardMonthlyMealFee,
                deductionAmount = deduction,
                netMealFee,
                isSynchronized = savedAdj != null
            };
        }).ToList();

        var totalSchoolDeduction = studentsSummary.Sum(s => s.deductionAmount);
        var totalAbsentDays = studentsSummary.Sum(s => s.absentDays);

        return Ok(new
        {
            month = m,
            year = y,
            totalStudents = students.Count,
            totalAbsentDays,
            totalSchoolDeduction,
            students = studentsSummary
        });
    }

    [HttpPost("api/billing/meal-deduction")]
    [HttpPost("api/tuition/meal-deduction")]
    public async Task<IActionResult> SyncMealDeduction([FromBody] JsonElement body, CancellationToken ct)
    {
        int currentMonth = DateTime.UtcNow.Month;
        int currentYear = DateTime.UtcNow.Year;
        string? classId = null;

        if (body.TryGetProperty("month", out var mProp) && mProp.TryGetInt32(out var mVal) && mVal is >= 1 and <= 12)
            currentMonth = mVal;
        if (body.TryGetProperty("year", out var yProp) && yProp.TryGetInt32(out var yVal) && yVal >= 2000)
            currentYear = yVal;
        if (body.TryGetProperty("classId", out var cProp) && cProp.ValueKind != JsonValueKind.Null)
            classId = cProp.ToString();

        var studentsQuery = @"SELECT ""Id"", ""TenHocSinh"", ""LopId"" FROM ""HocSinh""";
        var paramList = new List<(string, object?)>();
        if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var clsGuid))
        {
            studentsQuery += @" WHERE ""LopId"" = @clsId";
            paramList.Add(("@clsId", clsGuid));
        }

        var students = await QueryRowsAsync(studentsQuery, ct, paramList.ToArray());

        var monthlyAttendance = await QueryRowsAsync(@"
            SELECT ""HocSinhId"", ""Ngay"", ""TrangThai"", ""CoAnTrua""
            FROM ""DiemDanh""
            WHERE EXTRACT(MONTH FROM ""Ngay"") = @m
              AND EXTRACT(YEAR FROM ""Ngay"") = @y
              AND (""TrangThai"" LIKE '%Vắng%' OR ""CoAnTrua"" = false)
        ", ct, ("@m", currentMonth), ("@y", currentYear));

        var syncedCount = 0;

        foreach (var st in students)
        {
            if (st["Id"] is not Guid stGuid && !Guid.TryParse(Convert.ToString(st["Id"]), out stGuid))
                continue;

            var absences = monthlyAttendance.Where(a => string.Equals(Convert.ToString(a["HocSinhId"]), stGuid.ToString(), StringComparison.OrdinalIgnoreCase)).ToList();
            var absentDays = absences.Count;
            var deduction = absentDays * DailyMealRate;
            var reasonText = $"Khấu trừ tiền ăn tháng {currentMonth}/{currentYear} ({absentDays} ngày nghỉ không ăn trưa)";

            await ExecuteAsync(@"
                INSERT INTO ""ChildMealAdjustments"" (
                    ""ChildId"", ""Month"", ""Year"", ""AbsentDays"", ""DailyRate"", ""DeductionAmount"", ""Reason"", ""Status""
                ) VALUES (@cid, @m, @y, @days, @rate, @ded, @reason, 'APPLIED')
                ON CONFLICT (""ChildId"", ""Month"", ""Year"") 
                DO UPDATE SET 
                    ""AbsentDays"" = EXCLUDED.""AbsentDays"",
                    ""DailyRate"" = EXCLUDED.""DailyRate"",
                    ""DeductionAmount"" = EXCLUDED.""DeductionAmount"",
                    ""UpdatedAt"" = NOW()
            ", ct,
                ("@cid", stGuid),
                ("@m", currentMonth),
                ("@y", currentYear),
                ("@days", absentDays),
                ("@rate", DailyMealRate),
                ("@ded", deduction),
                ("@reason", reasonText));

            try
            {
                await ExecuteAsync(@"
                    UPDATE ""invoices""
                    SET 
                        ""DiscountAmount"" = @ded,
                        ""TotalAmount"" = GREATEST(0, ""SubTotal"" - @ded),
                        ""UpdatedAt"" = NOW()
                    WHERE ""ChildId"" = @cid
                ", ct, ("@ded", deduction), ("@cid", stGuid));
            }
            catch { }

            syncedCount++;
        }

        return Ok(new
        {
            success = true,
            message = $"Đã tự động tính toán và đồng bộ khấu trừ tiền ăn tháng {currentMonth}/{currentYear} cho {syncedCount} học sinh.",
            syncedCount,
            month = currentMonth,
            year = currentYear
        });
    }
}
