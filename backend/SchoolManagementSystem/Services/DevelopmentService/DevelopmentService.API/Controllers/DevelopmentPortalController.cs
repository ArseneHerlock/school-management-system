using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DevelopmentService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace DevelopmentService.API.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class DevelopmentPortalController(
    DevelopmentDbContext db,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration) : ControllerBase
{
    private static readonly string[] Indicator31Features =
    [
        "phys_balance_walk",
        "phys_hold_pencil",
        "phys_self_clean",
        "phys_toilet_dress",
        "phys_small_objects",
        "phys_stamina_active",
        "cog_curiosity_env",
        "cog_classify_objects",
        "cog_solve_problems",
        "cog_count_20",
        "cog_association",
        "cog_count_10",
        "cog_geometry_shape",
        "cog_compare_numbers",
        "lang_communicate_clear",
        "lang_follow_commands",
        "lang_listen_classroom",
        "lang_appropriate_words",
        "lang_tell_story",
        "lang_rhyme_poetry",
        "lang_voice_control",
        "lang_clear_pronounce",
        "lang_book_interest",
        "lang_write_name",
        "soc_finish_task_ontime",
        "soc_tidy_toys",
        "soc_emotion_stability",
        "soc_obey_rules",
        "soc_wait_turn",
        "aes_draw_creative",
        "aes_special_talent"
    ];

    private static readonly Dictionary<string, string> DomainPrefixMap = new()
    {
        ["phys"] = "Thể chất",
        ["cog"] = "Nhận thức",
        ["lang"] = "Ngôn ngữ",
        ["soc"] = "Tình cảm - Xã hội",
        ["aes"] = "Thẩm mĩ"
    };

    private Guid? GetAuthenticatedUserGuid()
    {
        var raw = User?.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User?.FindFirstValue("sub")
                  ?? User?.FindFirstValue("nameid")
                  ?? User?.FindFirstValue("id");
        return Guid.TryParse(raw, out var g) ? g : null;
    }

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
                var colName = reader.GetName(i);
                var val = reader.IsDBNull(i) ? null : reader.GetValue(i);
                if (val is string strVal && (colName is "Memberships" or "RadarScores" or "IndicatorsSnapshot" or "monthFlowers"))
                {
                    try
                    {
                        val = JsonSerializer.Deserialize<JsonElement>(strVal);
                    }
                    catch { }
                }
                dict[colName] = val;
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

    // ─────────────────────────────────────────────────────────────────────────
    // 1. ASSESSMENT BATCH (/api/development/assessment-batch & /api/assessment/batch)
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet("api/development/assessment-batch")]
    [HttpGet("api/assessment/batch")]
    public async Task<IActionResult> GetAssessmentBatch(
        [FromQuery] string? childId,
        [FromQuery] string? activityId,
        [FromQuery] string? classId,
        CancellationToken ct)
    {
        var sql = @"
            SELECT 
                a.""Id"" as ""id"",
                a.""ChildId"" as ""childId"",
                a.""DevelopmentCriterionId"" as ""developmentCriterionId"",
                a.""Result"" as ""result"",
                a.""AssessmentMethod"" as ""assessmentMethod"",
                a.""ActivityId"" as ""activityId"",
                a.""Evidence"" as ""evidence"",
                a.""Comment"" as ""comment"",
                a.""AssessedBy"" as ""assessedBy"",
                a.""AssessedAt"" as ""assessedAt""
            FROM ""ChildDevelopmentAssessments"" a
            WHERE 1=1
        ";
        var paramList = new List<(string, object?)>();
        if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var clsGuid))
        {
            sql += @" AND a.""ChildId"" IN (SELECT ""Id"" FROM ""HocSinh"" WHERE ""LopId"" = @classId)";
            paramList.Add(("@classId", clsGuid));
        }
        if (!string.IsNullOrWhiteSpace(childId) && Guid.TryParse(childId, out var cGuid))
        {
            sql += @" AND a.""ChildId"" = @childId";
            paramList.Add(("@childId", cGuid));
        }
        if (!string.IsNullOrWhiteSpace(activityId) && Guid.TryParse(activityId, out var aGuid))
        {
            sql += @" AND a.""ActivityId"" = @activityId";
            paramList.Add(("@activityId", aGuid));
        }
        sql += @" ORDER BY a.""AssessedAt"" DESC LIMIT 25000";

        var rows = await QueryRowsAsync(sql, ct, paramList.ToArray());
        return Ok(new { total = rows.Count, items = rows });
    }

    [HttpPost("api/development/assessment-batch")]
    [HttpPost("api/assessment/batch")]
    public async Task<IActionResult> PostAssessmentBatch([FromBody] JsonElement body, CancellationToken ct)
    {
        if (!body.TryGetProperty("items", out var itemsElem) || itemsElem.ValueKind != JsonValueKind.Array || itemsElem.GetArrayLength() == 0)
        {
            return Ok(new { success = true, count = 0, message = "Không có dữ liệu thay đổi để lưu." });
        }

        Guid? requestAssessor = null;
        if (body.TryGetProperty("assessedBy", out var abProp) && abProp.ValueKind == JsonValueKind.String && Guid.TryParse(abProp.GetString(), out var parsedAb))
        {
            requestAssessor = parsedAb;
        }
        requestAssessor ??= GetAuthenticatedUserGuid();

        Guid? requestActivityId = null;
        if (body.TryGetProperty("activityId", out var actProp) && actProp.ValueKind == JsonValueKind.String && Guid.TryParse(actProp.GetString(), out var parsedAct))
        {
            requestActivityId = parsedAct;
        }

        var deletes = new List<JsonElement>();
        var saves = new List<JsonElement>();

        foreach (var item in itemsElem.EnumerateArray())
        {
            if (!item.TryGetProperty("result", out var resProp) || resProp.ValueKind == JsonValueKind.Null || resProp.ValueKind == JsonValueKind.Undefined)
            {
                deletes.Add(item);
            }
            else if (resProp.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                saves.Add(item);
            }
        }

        foreach (var d in deletes)
        {
            if (d.TryGetProperty("existingId", out var exProp) && exProp.ValueKind == JsonValueKind.String && Guid.TryParse(exProp.GetString(), out var exGuid))
            {
                await ExecuteAsync(@"DELETE FROM ""ChildDevelopmentAssessments"" WHERE ""Id"" = @id", ct, ("@id", exGuid));
            }
            else if (d.TryGetProperty("childId", out var cProp) && Guid.TryParse(cProp.GetString(), out var cGuid) &&
                     d.TryGetProperty("developmentCriterionId", out var critProp) && Guid.TryParse(critProp.GetString(), out var critGuid))
            {
                await ExecuteAsync(@"DELETE FROM ""ChildDevelopmentAssessments"" WHERE ""ChildId"" = @cid AND ""DevelopmentCriterionId"" = @critId",
                    ct, ("@cid", cGuid), ("@critId", critGuid));
            }
        }

        if (saves.Count > 0)
        {
            foreach (var item in saves)
            {
                if (!item.TryGetProperty("childId", out var cProp) || !Guid.TryParse(cProp.GetString(), out var cGuid) ||
                    !item.TryGetProperty("developmentCriterionId", out var critProp) || !Guid.TryParse(critProp.GetString(), out var critGuid))
                {
                    continue;
                }

                var resultVal = item.GetProperty("result").GetBoolean();
                var comment = item.TryGetProperty("comment", out var cmProp) && cmProp.ValueKind == JsonValueKind.String ? cmProp.GetString() : null;
                var evidence = item.TryGetProperty("evidence", out var evProp) && evProp.ValueKind == JsonValueKind.String ? evProp.GetString() : null;

                Guid? itemActId = requestActivityId;
                if (item.TryGetProperty("activityId", out var iaProp) && iaProp.ValueKind == JsonValueKind.String && Guid.TryParse(iaProp.GetString(), out var parsedIa))
                {
                    itemActId = parsedIa;
                }

                Guid? assessorGuid = null;
                if (item.TryGetProperty("assessedBy", out var iabProp) && iabProp.ValueKind == JsonValueKind.String && Guid.TryParse(iabProp.GetString(), out var parsedIab))
                {
                    assessorGuid = parsedIab;
                }
                assessorGuid ??= requestAssessor;

                if (assessorGuid == null)
                {
                    // Tra cứu giáo viên chủ nhiệm thật của lớp bé đang học (không dùng GUID giả cứng)
                    var homeroomRows = await QueryRowsAsync(@"
                        SELECT l.""GiaoVienChuNhiemId""
                        FROM ""HocSinh"" s
                        JOIN ""Lop"" l ON s.""LopId"" = l.""Id""
                        WHERE s.""Id"" = @cid
                    ", ct, ("@cid", cGuid));
                    if (homeroomRows.Count > 0 && Guid.TryParse(Convert.ToString(homeroomRows[0]["GiaoVienChuNhiemId"]), out var gvGuid))
                    {
                        assessorGuid = gvGuid;
                    }
                }

                if (assessorGuid == null)
                {
                    return BadRequest(new
                    {
                        error = "Không xác định được mã định danh giáo viên/người đánh giá hợp lệ. Vui lòng đăng nhập tài khoản giáo viên phụ trách lớp trước khi chấm đánh giá."
                    });
                }

                Guid? targetId = null;
                if (item.TryGetProperty("existingId", out var exProp) && exProp.ValueKind == JsonValueKind.String && Guid.TryParse(exProp.GetString(), out var exGuid))
                {
                    targetId = exGuid;
                }
                else
                {
                    var existing = await QueryRowsAsync(@"
                        SELECT ""Id"" FROM ""ChildDevelopmentAssessments""
                        WHERE ""ChildId"" = @cid AND ""DevelopmentCriterionId"" = @critId
                        LIMIT 1
                    ", ct, ("@cid", cGuid), ("@critId", critGuid));
                    if (existing.Count > 0 && Guid.TryParse(Convert.ToString(existing[0]["Id"]), out var foundId))
                    {
                        targetId = foundId;
                    }
                }

                if (targetId.HasValue)
                {
                    await ExecuteAsync(@"
                        UPDATE ""ChildDevelopmentAssessments""
                        SET 
                            ""Result"" = @res,
                            ""Comment"" = COALESCE(@cm, ""Comment""),
                            ""Evidence"" = COALESCE(@ev, ""Evidence""),
                            ""ActivityId"" = COALESCE(@actId, ""ActivityId""),
                            ""AssessedBy"" = @assessor,
                            ""AssessedAt"" = NOW()
                        WHERE ""Id"" = @id
                    ", ct,
                        ("@res", resultVal),
                        ("@cm", string.IsNullOrWhiteSpace(comment) ? null : comment),
                        ("@ev", string.IsNullOrWhiteSpace(evidence) ? null : evidence),
                        ("@actId", itemActId),
                        ("@assessor", assessorGuid.Value),
                        ("@id", targetId.Value));
                }
                else
                {
                    await ExecuteAsync(@"
                        INSERT INTO ""ChildDevelopmentAssessments"" (
                            ""Id"", ""ChildId"", ""DevelopmentCriterionId"", ""Result"",
                            ""AssessmentMethod"", ""ActivityId"", ""Evidence"", ""Comment"",
                            ""AssessedBy"", ""AssessedAt""
                        ) VALUES (
                            gen_random_uuid(), @cid, @critId, @res, 'QuanSat', @actId, @ev, @cm, @assessor, NOW()
                        )
                    ", ct,
                        ("@cid", cGuid),
                        ("@critId", critGuid),
                        ("@res", resultVal),
                        ("@actId", itemActId),
                        ("@ev", string.IsNullOrWhiteSpace(evidence) ? null : evidence),
                        ("@cm", string.IsNullOrWhiteSpace(comment) ? null : comment),
                        ("@assessor", assessorGuid.Value));
                }
            }
        }

        return Ok(new
        {
            success = true,
            message = $"Đã lưu thành công {saves.Count} kết quả đánh giá chỉ số phát triển.",
            savedCount = saves.Count,
            deletedCount = deletes.Count
        });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 2. FCM CLUSTERING (/api/development/fcm & /api/fcm)
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet("api/development/fcm")]
    [HttpGet("api/fcm")]
    public async Task<IActionResult> GetFcm(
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
            var historyRows = await QueryRowsAsync(@"
                SELECT 
                    h.*,
                    s.""TenHocSinh"",
                    s.""NgaySinh"",
                    s.""GioiTinh""
                FROM ""ChildFCMHistory"" h
                JOIN ""HocSinh"" s ON h.""ChildId"" = s.""Id""
                WHERE h.""ChildId"" = @cid
                ORDER BY h.""Year"" ASC, h.""Month"" ASC, h.""CreatedAt"" ASC
            ", ct, ("@cid", cGuid));

            return Ok(new
            {
                childId,
                history = historyRows,
                latest = historyRows.Count > 0 ? historyRows[^1] : null
            });
        }

        if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var clsGuid))
        {
            var classRows = await QueryRowsAsync(@"
                SELECT 
                    s.""Id"" as ""ChildId"",
                    s.""TenHocSinh"",
                    s.""GioiTinh"",
                    s.""NgaySinh"",
                    h.""ClusterId"",
                    h.""ClusterName"",
                    h.""PreviousClusterId"",
                    h.""Trend"",
                    h.""Memberships"",
                    h.""RadarScores"",
                    h.""Month"",
                    h.""Year""
                FROM ""HocSinh"" s
                LEFT JOIN ""ChildFCMHistory"" h ON s.""Id"" = h.""ChildId"" AND h.""Month"" = @m AND h.""Year"" = @y
                WHERE s.""LopId"" = @clsId
                ORDER BY s.""TenHocSinh"" ASC
            ", ct, ("@m", m), ("@y", y), ("@clsId", clsGuid));

            int CountCluster(int c) => classRows.Count(r => r["ClusterId"] is int ci && ci == c);

            var clusterStats = new
            {
                cluster1Count = CountCluster(1),
                cluster2Count = CountCluster(2),
                cluster3Count = CountCluster(3),
                cluster4Count = CountCluster(4),
                unclusteredCount = classRows.Count(r => r["ClusterId"] == null),
                totalChildren = classRows.Count
            };

            return Ok(new
            {
                classId,
                month = m,
                year = y,
                stats = clusterStats,
                children = classRows
            });
        }

        var schoolStats = await QueryRowsAsync(@"
            SELECT 
                h.""ClusterId"",
                h.""ClusterName"",
                COUNT(h.""Id"")::int as ""Count""
            FROM ""ChildFCMHistory"" h
            WHERE h.""Month"" = @m AND h.""Year"" = @y
            GROUP BY h.""ClusterId"", h.""ClusterName""
            ORDER BY h.""ClusterId"" ASC
        ", ct, ("@m", m), ("@y", y));

        var classBreakdown = await QueryRowsAsync(@"
            SELECT 
                l.""Id"" as ""ClassId"",
                l.""TenLop"",
                COUNT(s.""Id"")::int as ""TotalStudents"",
                COUNT(CASE WHEN h.""ClusterId"" = 1 THEN 1 END)::int as ""Cluster1"",
                COUNT(CASE WHEN h.""ClusterId"" = 2 THEN 1 END)::int as ""Cluster2"",
                COUNT(CASE WHEN h.""ClusterId"" = 3 THEN 1 END)::int as ""Cluster3"",
                COUNT(CASE WHEN h.""ClusterId"" = 4 THEN 1 END)::int as ""Cluster4"",
                COUNT(CASE WHEN h.""ClusterId"" IS NOT NULL THEN 1 END)::int as ""Evaluated""
            FROM ""Lop"" l
            LEFT JOIN ""HocSinh"" s ON s.""LopId"" = l.""Id""
            LEFT JOIN ""ChildFCMHistory"" h ON h.""ChildId"" = s.""Id"" AND h.""Month"" = @m AND h.""Year"" = @y
            GROUP BY l.""Id"", l.""TenLop""
            ORDER BY l.""TenLop"" ASC
        ", ct, ("@m", m), ("@y", y));

        var trendStats = await QueryRowsAsync(@"
            SELECT 
                h.""Trend"",
                COUNT(h.""Id"")::int as ""Count""
            FROM ""ChildFCMHistory"" h
            WHERE h.""Month"" = @m AND h.""Year"" = @y
            GROUP BY h.""Trend""
        ", ct, ("@m", m), ("@y", y));

        var allChildren = await QueryRowsAsync(@"
            SELECT 
                s.""Id"" as ""ChildId"",
                s.""TenHocSinh"",
                s.""GioiTinh"",
                l.""TenLop"",
                h.""ClusterId"",
                h.""ClusterName"",
                h.""PreviousClusterId"",
                h.""Trend"",
                h.""Memberships"",
                h.""RadarScores""
            FROM ""ChildFCMHistory"" h
            JOIN ""HocSinh"" s ON s.""Id"" = h.""ChildId""
            LEFT JOIN ""Lop"" l ON l.""Id"" = s.""LopId""
            WHERE h.""Month"" = @m AND h.""Year"" = @y
            ORDER BY l.""TenLop"" ASC, s.""TenHocSinh"" ASC
        ", ct, ("@m", m), ("@y", y));

        return Ok(new
        {
            month = m,
            year = y,
            schoolStats,
            classBreakdown,
            trendStats,
            children = allChildren
        });
    }

    [HttpPost("api/development/fcm")]
    [HttpPost("api/fcm")]
    public async Task<IActionResult> RunFcm([FromBody] JsonElement body, CancellationToken ct)
    {
        string GetStr(string prop) =>
            body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

        var classIdStr = GetStr("classId");
        var childIdStr = GetStr("childId");
        var evaluatedByStr = GetStr("evaluatedBy");

        int currentMonth = DateTime.UtcNow.Month;
        int currentYear = DateTime.UtcNow.Year;
        if (body.TryGetProperty("month", out var mProp) && mProp.TryGetInt32(out var mVal) && mVal is >= 1 and <= 12)
            currentMonth = mVal;
        if (body.TryGetProperty("year", out var yProp) && yProp.TryGetInt32(out var yVal) && yVal >= 2000)
            currentYear = yVal;

        Guid? evaluatedByGuid = Guid.TryParse(evaluatedByStr, out var eb) ? eb : GetAuthenticatedUserGuid();

        var scope = GetStr("scope");
        var gradeIdStr = GetStr("gradeId");

        List<Dictionary<string, object?>> children;
        if (!string.IsNullOrWhiteSpace(childIdStr) && Guid.TryParse(childIdStr, out var cGuid))
        {
            children = await QueryRowsAsync(@"SELECT ""Id"", ""TenHocSinh"", ""LopId"" FROM ""HocSinh"" WHERE ""Id"" = @cid", ct, ("@cid", cGuid));
        }
        else if (!string.IsNullOrWhiteSpace(classIdStr) && Guid.TryParse(classIdStr, out var clsGuid))
        {
            children = await QueryRowsAsync(@"SELECT ""Id"", ""TenHocSinh"", ""LopId"" FROM ""HocSinh"" WHERE ""LopId"" = @clsId", ct, ("@clsId", clsGuid));
        }
        else if (!string.IsNullOrWhiteSpace(gradeIdStr) && Guid.TryParse(gradeIdStr, out var grGuid))
        {
            children = await QueryRowsAsync(@"
                SELECT s.""Id"", s.""TenHocSinh"", s.""LopId"" 
                FROM ""HocSinh"" s
                LEFT JOIN ""Lop"" l ON s.""LopId"" = l.""Id""
                WHERE l.""KhoiId"" = @grId OR s.""KhoiId"" = @grId
            ", ct, ("@grId", grGuid));
        }
        else if (scope is "ALL" or "SCHOOL" || string.IsNullOrWhiteSpace(classIdStr))
        {
            children = await QueryRowsAsync(@"SELECT ""Id"", ""TenHocSinh"", ""LopId"" FROM ""HocSinh"" ORDER BY ""TenHocSinh"" ASC", ct);
        }
        else
        {
            return BadRequest(new { error = "Thiếu mã lớp học, khối hoặc mã học sinh hợp lệ." });
        }

        if (children.Count == 0)
            return NotFound(new { error = "Không tìm thấy học sinh nào để phân cụm." });

        var devAssessments = await QueryRowsAsync(@"
            SELECT 
                a.""ChildId"",
                a.""Result"",
                COALESCE(c.""Code"", dac.""Code"", '') as ""CriterionCode"",
                COALESCE(c.""Name"", dac.""Name"", '') as ""CriterionName"",
                COALESCE(c.""DevelopmentDomainId"", dom.""Id"") as ""DevelopmentDomainId"",
                COALESCE(d.""Code"", dom.""Code"", '') as ""DomainCode"",
                COALESCE(d.""Name"", dom.""Name"", '') as ""DomainName"",
                COALESCE(act.""Code"", '') as ""ActivityCode"",
                COALESCE(act.""Name"", '') as ""ActivityName""
            FROM ""ChildDevelopmentAssessments"" a
            LEFT JOIN ""DevelopmentCriteria"" c ON a.""DevelopmentCriterionId"" = c.""Id""
            LEFT JOIN ""DevelopmentDomains"" d ON c.""DevelopmentDomainId"" = d.""Id""
            LEFT JOIN ""ActivityCriteria"" dac ON a.""DevelopmentCriterionId"" = dac.""Id""
            LEFT JOIN ""Activities"" act ON a.""ActivityId"" = act.""Id""
            LEFT JOIN ""DevelopmentDomains"" dom ON (
                (act.""Code"" LIKE '%PTTC%' AND act.""Code"" NOT LIKE '%PTTCXH%' AND dom.""Code"" = 'GDMN-PHYSICAL') OR
                (act.""Code"" LIKE '%PTNT%' AND dom.""Code"" = 'GDMN-COGNITION') OR
                (act.""Code"" LIKE '%PTNN%' AND dom.""Code"" = 'GDMN-LANGUAGE') OR
                (act.""Code"" LIKE '%PTTCXH%' AND dom.""Code"" = 'GDMN-SOCIAL-EMOTIONAL') OR
                (act.""Code"" LIKE '%PTTM%' AND dom.""Code"" = 'GDMN-AESTHETIC')
            )
        ", ct);

        List<Dictionary<string, object?>> oldAssessments;
        try
        {
            oldAssessments = await QueryRowsAsync(@"
                SELECT 
                    a.""ChildId"",
                    a.""Score"",
                    c.""Id"" as ""CriterionId"",
                    c.""Name"" as ""CriterionName""
                FROM ""Assessments"" a
                JOIN ""Criteria"" c ON a.""CriterionId"" = c.""Id""
            ", ct);
        }
        catch
        {
            oldAssessments = new List<Dictionary<string, object?>>();
        }

        var prevMonth = currentMonth == 1 ? 12 : currentMonth - 1;
        var prevYear = currentMonth == 1 ? currentYear - 1 : currentYear;

        var prevRecords = await QueryRowsAsync(
            @"SELECT ""ChildId"", ""ClusterId"" FROM ""ChildFCMHistory"" WHERE ""Month"" = @m AND ""Year"" = @y",
            ct, ("@m", prevMonth), ("@y", prevYear));

        var existingRecords = await QueryRowsAsync(
            @"SELECT ""Id"", ""ChildId"" FROM ""ChildFCMHistory"" WHERE ""Month"" = @m AND ""Year"" = @y",
            ct, ("@m", currentMonth), ("@y", currentYear));

        var prevClusterMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in prevRecords)
        {
            var cid = Convert.ToString(r["ChildId"]);
            if (!string.IsNullOrEmpty(cid) && r["ClusterId"] is int clId)
                prevClusterMap[cid] = clId;
        }

        var existingMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in existingRecords)
        {
            var cid = Convert.ToString(r["ChildId"]);
            if (!string.IsNullOrEmpty(cid) && Guid.TryParse(Convert.ToString(r["Id"]), out var exId))
                existingMap[cid] = exId;
        }

        var intakeSurveys = await QueryRowsAsync(@"
            SELECT LOWER(TRIM(""TenTre"")) as ""NormalizedName"", ""KhaoSatDauVao""
            FROM ""EnrollmentApplications""
            WHERE ""KhaoSatDauVao"" IS NOT NULL
        ", ct);

        var intakeSurveyMap = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        foreach (var sRow in intakeSurveys)
        {
            var name = Convert.ToString(sRow["NormalizedName"]) ?? "";
            var kVal = sRow["KhaoSatDauVao"];
            if (kVal != null)
            {
                try
                {
                    var jsonStr = kVal is string s ? s : kVal.ToString()!;
                    using var doc = JsonDocument.Parse(jsonStr);
                    intakeSurveyMap[name] = doc.RootElement.Clone();
                }
                catch { }
            }
        }

        var fcmBaseUrl = Environment.GetEnvironmentVariable("FCM_SERVICE_URL")
                         ?? configuration["FcmService:BaseUrl"]
                         ?? "http://localhost:8008";
        var httpClient = httpClientFactory.CreateClient();

        var results = new List<object>();

        foreach (var child in children)
        {
            if (!Guid.TryParse(Convert.ToString(child["Id"]), out var childGuid))
                continue;
            var cIdStr = childGuid.ToString();

            var myDevAss = devAssessments.Where(a => string.Equals(Convert.ToString(a["ChildId"]), cIdStr, StringComparison.OrdinalIgnoreCase)).ToList();
            var myOldAss = oldAssessments.Where(a => string.Equals(Convert.ToString(a["ChildId"]), cIdStr, StringComparison.OrdinalIgnoreCase)).ToList();

            var domainStats = new Dictionary<string, (int Pass, int Total)>
            {
                ["Thể chất"] = (0, 0),
                ["Nhận thức"] = (0, 0),
                ["Ngôn ngữ"] = (0, 0),
                ["Tình cảm - Xã hội"] = (0, 0),
                ["Thẩm mĩ"] = (0, 0)
            };

            var specificIndicators = new Dictionary<string, double>();

            void AddDomain(string domain, bool isPass)
            {
                var cur = domainStats[domain];
                domainStats[domain] = (cur.Pass + (isPass ? 1 : 0), cur.Total + 1);
            }

            foreach (var a in myDevAss)
            {
                var isPass = a["Result"] is bool b && b;
                var code = Convert.ToString(a["CriterionCode"]) ?? "";
                var actCode = Convert.ToString(a["ActivityCode"]) ?? "";
                var dName = (Convert.ToString(a["DomainName"]) ?? "").ToLowerInvariant();

                if (Indicator31Features.Contains(code))
                {
                    specificIndicators[code] = isPass ? 1.0 : 0.0;
                }

                if (dName.Contains("thể chất") || (actCode.Contains("PTTC") && !actCode.Contains("PTTCXH")) || (code.Contains("PTTC") && !code.Contains("PTTCXH")) || code.StartsWith("phys_"))
                    AddDomain("Thể chất", isPass);
                else if (dName.Contains("nhận thức") || actCode.Contains("PTNT") || code.Contains("PTNT") || code.StartsWith("cog_"))
                    AddDomain("Nhận thức", isPass);
                else if (dName.Contains("ngôn ngữ") || actCode.Contains("PTNN") || code.Contains("PTNN") || code.StartsWith("lang_"))
                    AddDomain("Ngôn ngữ", isPass);
                else if (dName.Contains("tình cảm") || actCode.Contains("PTTCXH") || code.Contains("PTTCXH") || code.StartsWith("soc_"))
                    AddDomain("Tình cảm - Xã hội", isPass);
                else if (dName.Contains("thẩm m") || actCode.Contains("PTTM") || code.Contains("PTTM") || code.StartsWith("aes_"))
                    AddDomain("Thẩm mĩ", isPass);
            }

            foreach (var a in myOldAss)
            {
                var score = Convert.ToDouble(a["Score"] ?? 0);
                var isPass = score >= 2.0;
                var cName = (Convert.ToString(a["CriterionName"]) ?? "").ToLowerInvariant();

                if (cName.Contains("thể chất")) AddDomain("Thể chất", isPass);
                else if (cName.Contains("nhận thức")) AddDomain("Nhận thức", isPass);
                else if (cName.Contains("ngôn ngữ")) AddDomain("Ngôn ngữ", isPass);
                else if (cName.Contains("tình cảm") || cName.Contains("xã hội")) AddDomain("Tình cảm - Xã hội", isPass);
                else if (cName.Contains("thẩm m") || cName.Contains("nghệ thuật")) AddDomain("Thẩm mĩ", isPass);
            }

            var totalAssessed = domainStats.Values.Sum(v => v.Total);
            var totalPassed = domainStats.Values.Sum(v => v.Pass);
            var overallRate = totalAssessed > 0 ? (double)totalPassed / totalAssessed : 0.0;
            var childNameNorm = (Convert.ToString(child["TenHocSinh"]) ?? "").Trim().ToLowerInvariant();
            var features5D = new Dictionary<string, double>();

            if (totalAssessed > 0)
            {
                features5D["TheChat"] = domainStats["Thể chất"].Total > 0 ? Math.Round((double)domainStats["Thể chất"].Pass / domainStats["Thể chất"].Total, 3) : Math.Round(overallRate, 3);
                features5D["NhanThuc"] = domainStats["Nhận thức"].Total > 0 ? Math.Round((double)domainStats["Nhận thức"].Pass / domainStats["Nhận thức"].Total, 3) : Math.Round(overallRate, 3);
                features5D["NgonNgu"] = domainStats["Ngôn ngữ"].Total > 0 ? Math.Round((double)domainStats["Ngôn ngữ"].Pass / domainStats["Ngôn ngữ"].Total, 3) : Math.Round(overallRate, 3);
                features5D["TinhCamXaHoi"] = domainStats["Tình cảm - Xã hội"].Total > 0 ? Math.Round((double)domainStats["Tình cảm - Xã hội"].Pass / domainStats["Tình cảm - Xã hội"].Total, 3) : Math.Round(overallRate, 3);
                features5D["ThamMy"] = domainStats["Thẩm mĩ"].Total > 0 ? Math.Round((double)domainStats["Thẩm mĩ"].Pass / domainStats["Thẩm mĩ"].Total, 3) : Math.Round(overallRate, 3);
            }
            else
            {
                // Trẻ mới nhập học: Lấy bảng khảo sát đầu vào (Intake Survey) 31 chỉ số do phụ huynh điền
                JsonElement? childIntake = null;
                if (body.TryGetProperty("intakeFeatures", out var intFeatsElem) &&
                    intFeatsElem.ValueKind == JsonValueKind.Object &&
                    intFeatsElem.TryGetProperty(cIdStr, out var cIntake) &&
                    cIntake.ValueKind == JsonValueKind.Object)
                {
                    childIntake = cIntake;
                }
                else if (intakeSurveyMap.TryGetValue(childNameNorm, out var survElem) && survElem.ValueKind == JsonValueKind.Object)
                {
                    childIntake = survElem;
                }

                if (childIntake.HasValue)
                {
                    var physList = new List<double>();
                    var cogList = new List<double>();
                    var langList = new List<double>();
                    var socList = new List<double>();
                    var aesList = new List<double>();

                    foreach (var prop in childIntake.Value.EnumerateObject())
                    {
                        var pName = prop.Name.ToLowerInvariant();
                        double val = 0.5;
                        if (prop.Value.ValueKind == JsonValueKind.Number && prop.Value.TryGetDouble(out var dv))
                            val = dv;
                        else if (prop.Value.ValueKind == JsonValueKind.String && double.TryParse(prop.Value.GetString(), CultureInfo.InvariantCulture, out var dv2))
                            val = dv2;

                        val = Math.Max(0.0, Math.Min(1.0, val));

                        if (pName.StartsWith("phys")) physList.Add(val);
                        else if (pName.StartsWith("cog")) cogList.Add(val);
                        else if (pName.StartsWith("lang")) langList.Add(val);
                        else if (pName.StartsWith("soc")) socList.Add(val);
                        else if (pName.StartsWith("aes")) aesList.Add(val);
                    }

                    // Tính trung bình cộng theo 5 lĩnh vực
                    features5D["TheChat"] = physList.Count > 0 ? Math.Round(physList.Average(), 3) : 0.88;
                    features5D["NhanThuc"] = cogList.Count > 0 ? Math.Round(cogList.Average(), 3) : 0.88;
                    features5D["NgonNgu"] = langList.Count > 0 ? Math.Round(langList.Average(), 3) : 0.82;
                    features5D["TinhCamXaHoi"] = socList.Count > 0 ? Math.Round(socList.Average(), 3) : 0.75;
                    features5D["ThamMy"] = aesList.Count > 0 ? Math.Round(aesList.Average(), 3) : 0.60;
                }
                else
                {
                    // Điểm khởi điểm chuẩn GDMN
                    features5D["TheChat"] = 0.88;
                    features5D["NhanThuc"] = 0.88;
                    features5D["NgonNgu"] = 0.82;
                    features5D["TinhCamXaHoi"] = 0.75;
                    features5D["ThamMy"] = 0.60;
                }
            }

            var reqJson = JsonSerializer.Serialize(new { child_id = cIdStr, features = features5D });
            using var resp = await httpClient.PostAsync(
                $"{fcmBaseUrl.TrimEnd('/')}/api/v1/fcm/predict",
                new StringContent(reqJson, Encoding.UTF8, "application/json"),
                ct);

            if (!resp.IsSuccessStatusCode)
            {
                var errTxt = await resp.Content.ReadAsStringAsync(ct);
                return StatusCode((int)resp.StatusCode, new { error = $"FCM Microservice error: {errTxt}" });
            }

            var fcmData = JsonSerializer.Deserialize<JsonElement>(await resp.Content.ReadAsStringAsync(ct));
            var clusterId = fcmData.GetProperty("cluster_id").GetInt32();
            var clusterName = fcmData.GetProperty("cluster_name").GetString() ?? "";
            var clusterTag = fcmData.TryGetProperty("cluster_tag", out var ctProp) ? ctProp.GetString() : "";
            var memberships = fcmData.GetProperty("memberships");
            var radarScores = fcmData.GetProperty("radar_scores");
            var featuresSnapshot = fcmData.TryGetProperty("features_5d", out var fsProp) ? fsProp : (fcmData.TryGetProperty("radar_scores", out var rsProp) ? rsProp : default);

            int? prevClusterId = prevClusterMap.TryGetValue(cIdStr, out var pcl) ? pcl : null;
            var trend = "MAINTAIN";
            if (prevClusterId.HasValue)
            {
                if (prevClusterId.Value == 4 && clusterId < 4) trend = "IMPROVED";
                else if (prevClusterId.Value == 3 && clusterId < 3) trend = "IMPROVED";
                else if (prevClusterId.Value < clusterId) trend = "ATTENTION";
            }

            Guid? childClassGuid = Guid.TryParse(Convert.ToString(child["LopId"]), out var clg)
                ? clg
                : (Guid.TryParse(classIdStr, out var clg2) ? clg2 : null);

            if (existingMap.TryGetValue(cIdStr, out var existingHistoryId))
            {
                await ExecuteAsync(@"
                    UPDATE ""ChildFCMHistory""
                    SET 
                        ""ClusterId"" = @cId,
                        ""ClusterName"" = @cName,
                        ""PreviousClusterId"" = @prevId,
                        ""Trend"" = @trend,
                        ""Memberships"" = @mem::jsonb,
                        ""RadarScores"" = @radar::jsonb,
                        ""IndicatorsSnapshot"" = @snap::jsonb,
                        ""EvaluatedBy"" = @evalBy,
                        ""CreatedAt"" = NOW()
                    WHERE ""Id"" = @id
                ", ct,
                    ("@cId", clusterId),
                    ("@cName", clusterName),
                    ("@prevId", prevClusterId),
                    ("@trend", trend),
                    ("@mem", memberships.GetRawText()),
                    ("@radar", radarScores.GetRawText()),
                    ("@snap", featuresSnapshot.ValueKind != JsonValueKind.Undefined ? featuresSnapshot.GetRawText() : "{}"),
                    ("@evalBy", evaluatedByGuid),
                    ("@id", existingHistoryId));
            }
            else
            {
                await ExecuteAsync(@"
                    INSERT INTO ""ChildFCMHistory"" (
                        ""ChildId"", ""ClassId"", ""Month"", ""Year"", ""ClusterId"", ""ClusterName"",
                        ""PreviousClusterId"", ""Trend"", ""Memberships"", ""RadarScores"",
                        ""IndicatorsSnapshot"", ""EvaluatedBy""
                    ) VALUES (
                        @childId, @classId, @m, @y, @cId, @cName, @prevId, @trend,
                        @mem::jsonb, @radar::jsonb, @snap::jsonb, @evalBy
                    )
                ", ct,
                    ("@childId", childGuid),
                    ("@classId", childClassGuid),
                    ("@m", currentMonth),
                    ("@y", currentYear),
                    ("@cId", clusterId),
                    ("@cName", clusterName),
                    ("@prevId", prevClusterId),
                    ("@trend", trend),
                    ("@mem", memberships.GetRawText()),
                    ("@radar", radarScores.GetRawText()),
                    ("@snap", featuresSnapshot.ValueKind != JsonValueKind.Undefined ? featuresSnapshot.GetRawText() : "{}"),
                    ("@evalBy", evaluatedByGuid));
            }

            results.Add(new
            {
                childId = childGuid,
                childName = child["TenHocSinh"],
                clusterId,
                clusterName,
                clusterTag,
                previousClusterId = prevClusterId,
                trend,
                memberships,
                radarScores
            });
        }

        return Ok(new
        {
            success = true,
            message = $"Đã phân cụm FCM thành công cho {results.Count} học sinh.",
            month = currentMonth,
            year = currentYear,
            results
        });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 3. FRIDAY AWARDS (/api/development/friday-awards & /api/friday-awards)
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet("api/development/friday-awards")]
    [HttpGet("api/friday-awards")]
    public async Task<IActionResult> GetFridayAwards(
        [FromQuery] string? classId,
        [FromQuery] string? childId,
        [FromQuery] string? date,
        [FromQuery] int? month,
        [FromQuery] int? year,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(childId) && string.IsNullOrWhiteSpace(classId) && Guid.TryParse(childId, out var cGuid))
        {
            var childRes = await QueryRowsAsync(@"SELECT ""LopId"" FROM ""HocSinh"" WHERE ""Id"" = @cid", ct, ("@cid", cGuid));
            if (childRes.Count > 0 && childRes[0]["LopId"] != null)
            {
                classId = Convert.ToString(childRes[0]["LopId"]);
            }
        }

        if (!Guid.TryParse(classId, out var clsGuid))
            return BadRequest(new { error = "Thiếu mã lớp học hoặc mã học sinh hợp lệ." });

        var targetDateStr = !string.IsNullOrWhiteSpace(date) && date.Length >= 10
            ? date[..10]
            : DateTime.UtcNow.ToString("yyyy-MM-dd");

        if (!DateTime.TryParseExact(targetDateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            dt = DateTime.UtcNow.Date;

        var dayOfWeek = (int)dt.DayOfWeek;
        var diffToMonday = dayOfWeek == 0 ? -6 : 1 - dayOfWeek;
        var mondayDate = dt.AddDays(diffToMonday);
        var fridayDate = mondayDate.AddDays(4);

        var mondayStr = mondayDate.ToString("yyyy-MM-dd");
        var fridayStr = fridayDate.ToString("yyyy-MM-dd");

        var m = month is >= 1 and <= 12 ? month.Value : dt.Month;
        var y = year is >= 2000 ? year.Value : dt.Year;

        var students = await QueryRowsAsync(
            @"SELECT ""Id"", ""TenHocSinh"", ""NgaySinh"", ""GioiTinh"" FROM ""HocSinh"" WHERE ""LopId"" = @clsId ORDER BY ""TenHocSinh"" ASC",
            ct, ("@clsId", clsGuid));

        var attendanceRows = await QueryRowsAsync(@"
            SELECT ""HocSinhId"", ""Ngay"", ""TrangThai""
            FROM ""DiemDanh""
            WHERE DATE(""Ngay"") >= DATE(@mon::date) AND DATE(""Ngay"") <= DATE(@fri::date)
        ", ct, ("@mon", mondayStr), ("@fri", fridayStr));

        var flowerSummary = await QueryRowsAsync(@"
            SELECT 
                r.""ChildId"",
                COUNT(CASE WHEN f.""IsRevoked"" = FALSE AND f.""FlowerType"" NOT IN ('2', 'Vàng') THEN 1 END)::int AS ""monthFlowerCount"",
                COUNT(CASE WHEN f.""IsRevoked"" = FALSE AND f.""FlowerType"" IN ('2', 'Vàng') THEN 1 END)::int AS ""monthStarCount"",
                COALESCE(
                    json_agg(
                        json_build_object(
                            'id', f.""Id"",
                            'date', TO_CHAR(f.""FlowerDate"", 'YYYY-MM-DD'),
                            'type', f.""FlowerType"",
                            'reason', f.""Reason""
                        ) ORDER BY f.""FlowerDate"" ASC
                    ) FILTER (WHERE f.""Id"" IS NOT NULL AND f.""IsRevoked"" = FALSE),
                    '[]'::json
                )::text AS ""monthFlowers""
            FROM ""good_child_records"" r
            JOIN ""good_child_flowers"" f ON f.""GoodChildRecordId"" = r.""Id""
            WHERE r.""Month"" = @m AND r.""Year"" = @y
            GROUP BY r.""ChildId""
        ", ct, ("@m", m), ("@y", y));

        var flowerStatsMap = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in flowerSummary)
        {
            var cid = Convert.ToString(f["ChildId"]);
            if (!string.IsNullOrEmpty(cid)) flowerStatsMap[cid] = f;
        }

        var allTimeCounts = await QueryRowsAsync(@"
            SELECT r.""ChildId"", COUNT(f.""Id"")::int as ""allTimeFlowers""
            FROM ""good_child_records"" r
            JOIN ""good_child_flowers"" f ON f.""GoodChildRecordId"" = r.""Id""
            WHERE f.""IsRevoked"" = FALSE
            GROUP BY r.""ChildId""
        ", ct);

        var allTimeMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in allTimeCounts)
        {
            var cid = Convert.ToString(r["ChildId"]);
            if (!string.IsNullOrEmpty(cid)) allTimeMap[cid] = Convert.ToInt32(r["allTimeFlowers"] ?? 0);
        }

        var existingTodayFlowers = await QueryRowsAsync(@"
            SELECT r.""ChildId""
            FROM ""good_child_flowers"" f
            JOIN ""good_child_records"" r ON f.""GoodChildRecordId"" = r.""Id""
            WHERE r.""Month"" = @m AND r.""Year"" = @y AND DATE(f.""FlowerDate"") = DATE(@dt::date) AND f.""IsRevoked"" = FALSE
        ", ct, ("@m", m), ("@y", y), ("@dt", targetDateStr));

        var awardedTodaySet = new HashSet<string>(
            existingTodayFlowers.Select(f => Convert.ToString(f["ChildId"]) ?? ""),
            StringComparer.OrdinalIgnoreCase);

        var childrenQualification = students.Select(s =>
        {
            var cId = Convert.ToString(s["Id"]) ?? "";
            var childAtt = attendanceRows.Where(a => string.Equals(Convert.ToString(a["HocSinhId"]), cId, StringComparison.OrdinalIgnoreCase)).ToList();

            var presentCount = childAtt.Count(a =>
            {
                var tt = Convert.ToString(a["TrangThai"]) ?? "";
                return tt is "Có mặt" or "Đi trễ" or "Đi muộn";
            });
            var excusedCount = childAtt.Count(a => Convert.ToString(a["TrangThai"]) == "Vắng có phép");
            var unexcusedCount = childAtt.Count(a => Convert.ToString(a["TrangThai"]) == "Vắng không phép");

            var isQualified = (presentCount >= 3 || (presentCount >= 2 && excusedCount >= 2)) && unexcusedCount == 0;

            flowerStatsMap.TryGetValue(cId, out var flowerStat);
            var mFlowers = flowerStat != null ? Convert.ToInt32(flowerStat["monthFlowerCount"] ?? 0) : 0;
            var mStars = flowerStat != null ? Convert.ToInt32(flowerStat["monthStarCount"] ?? 0) : 0;
            var totalAllTime = allTimeMap.TryGetValue(cId, out var at) ? at : 0;
            var flowersList = flowerStat != null && flowerStat.TryGetValue("monthFlowers", out var mf) ? mf : Array.Empty<object>();

            var hasAwardedToday = awardedTodaySet.Contains(cId);

            return new
            {
                childId = s["Id"],
                childName = s["TenHocSinh"],
                gender = s["GioiTinh"],
                presentDays = presentCount,
                excusedDays = excusedCount,
                unexcusedDays = unexcusedCount,
                isQualified,
                hasAwardedToday,
                reasonText = isQualified
                    ? $"Chuyên cần tốt ({presentCount} ngày đi học ngoan, nề nếp tốt)"
                    : unexcusedCount > 0
                        ? $"Có {unexcusedCount} buổi vắng không phép trong tuần"
                        : $"Nghỉ học nhiều (chỉ đi học {presentCount} ngày trong tuần)",
                monthFlowerCount = mFlowers,
                monthStarCount = mStars,
                totalFlowerCount = totalAllTime,
                hasMonthlyStar = mStars > 0 || mFlowers >= 4,
                monthFlowers = flowersList
            };
        }).ToList();

        return Ok(new
        {
            classId,
            weekRange = new { monday = mondayStr, friday = fridayStr },
            targetDate = targetDateStr,
            month = m,
            year = y,
            totalCount = childrenQualification.Count,
            qualifiedCount = childrenQualification.Count(c => c.isQualified),
            awardedCount = childrenQualification.Count(c => c.hasAwardedToday),
            monthlyStarsCount = childrenQualification.Count(c => c.hasMonthlyStar),
            children = childrenQualification
        });
    }

    [HttpPost("api/development/friday-awards")]
    [HttpPost("api/friday-awards")]
    public async Task<IActionResult> PostFridayAwards([FromBody] JsonElement body, CancellationToken ct)
    {
        string GetStr(string prop) =>
            body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

        var classIdStr = GetStr("classId");
        var awardDateStr = GetStr("awardDate");
        var reason = GetStr("reason");
        var teacherUserIdStr = GetStr("teacherUserId");

        if (!Guid.TryParse(classIdStr, out var clsGuid) ||
            !body.TryGetProperty("awardedChildIds", out var childIdsElem) ||
            childIdsElem.ValueKind != JsonValueKind.Array ||
            childIdsElem.GetArrayLength() == 0)
        {
            return BadRequest(new { error = "Thiếu mã lớp hoặc danh sách học sinh nhận phiếu." });
        }

        var targetDateStr = !string.IsNullOrWhiteSpace(awardDateStr) && awardDateStr.Length >= 10
            ? awardDateStr[..10]
            : DateTime.UtcNow.ToString("yyyy-MM-dd");

        if (!DateTime.TryParseExact(targetDateStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var targetDate))
            targetDate = DateTime.UtcNow.Date;

        var month = targetDate.Month;
        var year = targetDate.Year;

        // Xác định giáo viên hợp lệ từ request, JWT hoặc giáo viên chủ nhiệm của lớp (TUYỆT ĐỐI KHÔNG GÁN CỨNG GUID GIẢ)
        Guid? awardingTeacherGuid = Guid.TryParse(teacherUserIdStr, out var tGuid) ? tGuid : GetAuthenticatedUserGuid();
        if (awardingTeacherGuid == null)
        {
            var lopRows = await QueryRowsAsync(@"SELECT ""GiaoVienChuNhiemId"" FROM ""Lop"" WHERE ""Id"" = @clsId", ct, ("@clsId", clsGuid));
            if (lopRows.Count > 0 && Guid.TryParse(Convert.ToString(lopRows[0]["GiaoVienChuNhiemId"]), out var gvGuid))
            {
                awardingTeacherGuid = gvGuid;
            }
        }

        if (awardingTeacherGuid == null)
        {
            return BadRequest(new
            {
                error = "Không xác định được giáo viên phát phiếu. Vui lòng đăng nhập tài khoản giáo viên hoặc phân công giáo viên chủ nhiệm cho lớp này."
            });
        }

        var awardedCount = 0;
        var monthlyStarsCount = 0;

        foreach (var childIdItem in childIdsElem.EnumerateArray())
        {
            if (!Guid.TryParse(childIdItem.GetString(), out var childGuid))
                continue;

            var recordRows = await QueryRowsAsync(
                @"SELECT ""Id"" FROM ""good_child_records"" WHERE ""ChildId"" = @cid AND ""Month"" = @m AND ""Year"" = @y LIMIT 1",
                ct, ("@cid", childGuid), ("@m", month), ("@y", year));

            Guid recordId;
            if (recordRows.Count == 0)
            {
                recordId = Guid.NewGuid();
                await ExecuteAsync(@"
                    INSERT INTO ""good_child_records"" (""Id"", ""ChildId"", ""Month"", ""Year"", ""TeacherId"", ""CreatedAtUtc"", ""UpdatedAtUtc"")
                    VALUES (@id, @cid, @m, @y, @tid, NOW(), NOW())
                ", ct, ("@id", recordId), ("@cid", childGuid), ("@m", month), ("@y", year), ("@tid", awardingTeacherGuid.Value));
            }
            else
            {
                recordId = Guid.Parse(Convert.ToString(recordRows[0]["Id"])!);
            }

            var alreadyAwarded = await QueryRowsAsync(@"
                SELECT ""Id"" FROM ""good_child_flowers""
                WHERE ""GoodChildRecordId"" = @rid AND DATE(""FlowerDate"") = DATE(@dt::date) AND ""IsRevoked"" = FALSE
            ", ct, ("@rid", recordId), ("@dt", targetDateStr));

            if (alreadyAwarded.Count == 0)
            {
                await ExecuteAsync(@"
                    INSERT INTO ""good_child_flowers"" (""Id"", ""GoodChildRecordId"", ""FlowerDate"", ""FlowerType"", ""Reason"", ""AwardedBy"", ""IsRevoked"", ""CreatedAtUtc"")
                    VALUES (gen_random_uuid(), @rid, @dt::date, '1', @reason, @by, FALSE, NOW())
                ", ct,
                    ("@rid", recordId),
                    ("@dt", targetDateStr),
                    ("@reason", string.IsNullOrWhiteSpace(reason) ? "Phiếu Bé Ngoan Thứ 6" : reason),
                    ("@by", awardingTeacherGuid.Value));
                awardedCount++;
            }

            var countRes = await QueryRowsAsync(@"
                SELECT COUNT(*)::int as ""Count""
                FROM ""good_child_flowers""
                WHERE ""GoodChildRecordId"" = @rid AND ""FlowerType"" NOT IN ('2', 'Vàng') AND ""IsRevoked"" = FALSE
            ", ct, ("@rid", recordId));

            var smallFlowersCount = countRes.Count > 0 ? Convert.ToInt32(countRes[0]["Count"] ?? 0) : 0;
            if (smallFlowersCount >= 4)
            {
                var bonusRes = await QueryRowsAsync(@"
                    SELECT ""Id"" FROM ""good_child_flowers""
                    WHERE ""GoodChildRecordId"" = @rid AND ""FlowerType"" IN ('2', 'Vàng') AND ""IsRevoked"" = FALSE
                ", ct, ("@rid", recordId));

                if (bonusRes.Count == 0)
                {
                    await ExecuteAsync(@"
                        INSERT INTO ""good_child_flowers"" (""Id"", ""GoodChildRecordId"", ""FlowerDate"", ""FlowerType"", ""Reason"", ""AwardedBy"", ""IsRevoked"", ""CreatedAtUtc"")
                        VALUES (gen_random_uuid(), @rid, @dt::date, '2', 'Bé Ngoan Xuất Sắc Của Tháng (Đạt 4/4 tuần)', @by, FALSE, NOW())
                    ", ct, ("@rid", recordId), ("@dt", targetDateStr), ("@by", awardingTeacherGuid.Value));
                    monthlyStarsCount++;
                }
            }
        }

        return Ok(new
        {
            success = true,
            message = $"Đã phát thành công Phiếu Bé Ngoan cho {awardedCount} bé. {(monthlyStarsCount > 0 ? $"Có {monthlyStarsCount} bé đạt Ngôi Sao Bé Ngoan Tháng!" : "")}",
            awardedCount,
            monthlyStarsCount
        });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 4. GOOD CHILD DELIVERY (/api/development/good-child-delivery & /api/good-child-delivery)
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet("api/development/good-child-delivery")]
    [HttpGet("api/good-child-delivery")]
    public async Task<IActionResult> GetGoodChildDelivery(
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
            var res = await QueryRowsAsync(
                @"SELECT ""IsDelivered"", ""DeliveredAtUtc"" FROM ""good_child_records"" WHERE ""ChildId"" = @cid AND ""Month"" = @m AND ""Year"" = @y LIMIT 1",
                ct, ("@cid", cGuid), ("@m", m), ("@y", y));

            var isDelivered = res.Count > 0 && res[0]["IsDelivered"] is bool b && b;
            var deliveredAt = res.Count > 0 ? res[0]["DeliveredAtUtc"] : null;
            return Ok(new { childId, month = m, year = y, isDelivered, deliveredAt });
        }

        if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var clsGuid))
        {
            var rows = await QueryRowsAsync(@"
                SELECT 
                    h.""Id"" as ""childId"",
                    COALESCE(r.""IsDelivered"", FALSE) as ""isDelivered"",
                    r.""DeliveredAtUtc"" as ""deliveredAt""
                FROM ""HocSinh"" h
                LEFT JOIN ""good_child_records"" r ON r.""ChildId"" = h.""Id"" AND r.""Month"" = @m AND r.""Year"" = @y
                WHERE h.""LopId"" = @clsId
            ", ct, ("@clsId", clsGuid), ("@m", m), ("@y", y));

            var deliveredMap = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            var deliveredCount = 0;
            foreach (var r in rows)
            {
                var d = r["isDelivered"] is bool b && b;
                var cid = Convert.ToString(r["childId"])?.ToLowerInvariant() ?? "";
                deliveredMap[cid] = d;
                if (d) deliveredCount++;
            }

            var totalCount = rows.Count;
            return Ok(new
            {
                classId,
                month = m,
                year = y,
                isDelivered = totalCount > 0 && deliveredCount == totalCount,
                deliveredCount,
                totalCount,
                childrenMap = deliveredMap
            });
        }

        return BadRequest(new { error = "Thiếu childId hoặc classId" });
    }

    [HttpPost("api/development/good-child-delivery")]
    [HttpPost("api/good-child-delivery")]
    public async Task<IActionResult> PostGoodChildDelivery([FromBody] JsonElement body, CancellationToken ct)
    {
        string GetStr(string prop) =>
            body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

        var childIdStr = GetStr("childId");
        var classIdStr = GetStr("classId");
        var teacherUserIdStr = GetStr("teacherUserId");

        var m = body.TryGetProperty("month", out var mProp) && mProp.TryGetInt32(out var mVal) && mVal is >= 1 and <= 12
            ? mVal
            : DateTime.UtcNow.Month;
        var y = body.TryGetProperty("year", out var yProp) && yProp.TryGetInt32(out var yVal) && yVal >= 2000
            ? yVal
            : DateTime.UtcNow.Year;
        var isDelivered = body.TryGetProperty("delivered", out var dProp) && dProp.ValueKind == JsonValueKind.True;

        // Xác thực giáo viên thật (TUYỆT ĐỐI KHÔNG DÙNG GUID GIẢ CỨNG)
        Guid? teacherGuid = Guid.TryParse(teacherUserIdStr, out var tGuid) ? tGuid : GetAuthenticatedUserGuid();
        if (teacherGuid == null && Guid.TryParse(classIdStr, out var clsLookupGuid))
        {
            var lop = await QueryRowsAsync(@"SELECT ""GiaoVienChuNhiemId"" FROM ""Lop"" WHERE ""Id"" = @clsId", ct, ("@clsId", clsLookupGuid));
            if (lop.Count > 0 && Guid.TryParse(Convert.ToString(lop[0]["GiaoVienChuNhiemId"]), out var gvGuid))
                teacherGuid = gvGuid;
        }
        if (teacherGuid == null && Guid.TryParse(childIdStr, out var chLookupGuid))
        {
            var lop = await QueryRowsAsync(@"
                SELECT l.""GiaoVienChuNhiemId""
                FROM ""HocSinh"" s
                JOIN ""Lop"" l ON s.""LopId"" = l.""Id""
                WHERE s.""Id"" = @cid
            ", ct, ("@cid", chLookupGuid));
            if (lop.Count > 0 && Guid.TryParse(Convert.ToString(lop[0]["GiaoVienChuNhiemId"]), out var gvGuid))
                teacherGuid = gvGuid;
        }

        if (!string.IsNullOrWhiteSpace(childIdStr) && Guid.TryParse(childIdStr, out var cGuid))
        {
            var rec = await QueryRowsAsync(
                @"SELECT ""Id"" FROM ""good_child_records"" WHERE ""ChildId"" = @cid AND ""Month"" = @m AND ""Year"" = @y LIMIT 1",
                ct, ("@cid", cGuid), ("@m", m), ("@y", y));

            if (rec.Count == 0)
            {
                if (teacherGuid == null)
                {
                    return BadRequest(new { error = "Không xác định được giáo viên phụ trách lớp để khởi tạo sổ bé ngoan." });
                }
                await ExecuteAsync(@"
                    INSERT INTO ""good_child_records"" (""Id"", ""ChildId"", ""Month"", ""Year"", ""TeacherId"", ""IsDelivered"", ""DeliveredAtUtc"", ""CreatedAtUtc"", ""UpdatedAtUtc"")
                    VALUES (gen_random_uuid(), @cid, @m, @y, @tid, @del, (CASE WHEN @del THEN NOW() ELSE NULL END), NOW(), NOW())
                ", ct, ("@cid", cGuid), ("@m", m), ("@y", y), ("@tid", teacherGuid.Value), ("@del", isDelivered));
            }
            else
            {
                await ExecuteAsync(@"
                    UPDATE ""good_child_records""
                    SET ""IsDelivered"" = @del,
                        ""DeliveredAtUtc"" = (CASE WHEN @del THEN NOW() ELSE NULL END),
                        ""UpdatedAtUtc"" = NOW()
                    WHERE ""ChildId"" = @cid AND ""Month"" = @m AND ""Year"" = @y
                ", ct, ("@del", isDelivered), ("@cid", cGuid), ("@m", m), ("@y", y));
            }

            return Ok(new
            {
                success = true,
                delivered = isDelivered,
                message = isDelivered
                    ? $"Đã bàn giao Sổ Bé Ngoan tháng {m}/{y} cho phụ huynh!"
                    : $"Đã thu hồi Sổ Bé Ngoan tháng {m}/{y} để cập nhật!"
            });
        }

        if (!string.IsNullOrWhiteSpace(classIdStr) && Guid.TryParse(classIdStr, out var clsGuid))
        {
            var students = await QueryRowsAsync(@"SELECT ""Id"" FROM ""HocSinh"" WHERE ""LopId"" = @clsId", ct, ("@clsId", clsGuid));
            if (students.Count == 0)
                return NotFound(new { error = "Không tìm thấy học sinh nào trong lớp" });

            foreach (var s in students)
            {
                if (!Guid.TryParse(Convert.ToString(s["Id"]), out var sGuid)) continue;
                var rec = await QueryRowsAsync(
                    @"SELECT ""Id"" FROM ""good_child_records"" WHERE ""ChildId"" = @cid AND ""Month"" = @m AND ""Year"" = @y LIMIT 1",
                    ct, ("@cid", sGuid), ("@m", m), ("@y", y));

                if (rec.Count == 0)
                {
                    if (teacherGuid == null)
                        return BadRequest(new { error = "Không xác định được giáo viên phụ trách lớp để bàn giao sổ bé ngoan." });

                    await ExecuteAsync(@"
                        INSERT INTO ""good_child_records"" (""Id"", ""ChildId"", ""Month"", ""Year"", ""TeacherId"", ""IsDelivered"", ""DeliveredAtUtc"", ""CreatedAtUtc"", ""UpdatedAtUtc"")
                        VALUES (gen_random_uuid(), @cid, @m, @y, @tid, @del, (CASE WHEN @del THEN NOW() ELSE NULL END), NOW(), NOW())
                    ", ct, ("@cid", sGuid), ("@m", m), ("@y", y), ("@tid", teacherGuid.Value), ("@del", isDelivered));
                }
            }

            await ExecuteAsync(@"
                UPDATE ""good_child_records""
                SET ""IsDelivered"" = @del,
                    ""DeliveredAtUtc"" = (CASE WHEN @del THEN NOW() ELSE NULL END),
                    ""UpdatedAtUtc"" = NOW()
                WHERE ""ChildId"" IN (SELECT ""Id"" FROM ""HocSinh"" WHERE ""LopId"" = @clsId)
                  AND ""Month"" = @m AND ""Year"" = @y
            ", ct, ("@del", isDelivered), ("@clsId", clsGuid), ("@m", m), ("@y", y));

            return Ok(new
            {
                success = true,
                delivered = isDelivered,
                count = students.Count,
                message = isDelivered
                    ? $"Đã bàn giao toàn bộ sổ bé ngoan tháng {m}/{y} của lớp cho phụ huynh!"
                    : $"Đã thu hồi toàn bộ sổ bé ngoan tháng {m}/{y} của lớp để giáo viên cập nhật!"
            });
        }

        return BadRequest(new { error = "Thiếu childId hoặc classId" });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 5. YEAR-END AWARDS (/api/development/year-end-awards & /api/year-end-awards)
    // ─────────────────────────────────────────────────────────────────────────

    [HttpGet("api/development/year-end-awards")]
    [HttpGet("api/year-end-awards")]
    public async Task<IActionResult> GetYearEndAwards(
        [FromQuery] string? childId,
        [FromQuery] string? classId,
        [FromQuery] string? schoolYear,
        [FromQuery] int? semester,
        CancellationToken ct)
    {
        var sy = string.IsNullOrWhiteSpace(schoolYear) ? "2026-2027" : schoolYear;
        var sem = semester ?? 0;

        if (!string.IsNullOrWhiteSpace(childId) && Guid.TryParse(childId, out var cGuid))
        {
            var hasExplicitFilter = !string.IsNullOrWhiteSpace(schoolYear) || semester.HasValue;
            var awardRows = hasExplicitFilter
                ? await QueryRowsAsync(@"
                    SELECT 
                        a.*,
                        s.""TenHocSinh"",
                        s.""NgaySinh"",
                        s.""GioiTinh"",
                        l.""TenLop""
                    FROM ""SchoolYearAwards"" a
                    JOIN ""HocSinh"" s ON a.""ChildId"" = s.""Id""
                    LEFT JOIN ""Lop"" l ON a.""ClassId"" = l.""Id""
                    WHERE a.""ChildId"" = @cid AND a.""SchoolYear"" = @sy AND a.""Semester"" = @sem
                    ORDER BY CASE WHEN a.""Status"" = 'APPROVED' THEN 0 WHEN a.""Status"" = 'SUBMITTED' THEN 1 ELSE 2 END,
                             a.""ApprovedAt"" DESC NULLS LAST, a.""CreatedAt"" DESC
                ", ct, ("@cid", cGuid), ("@sy", sy), ("@sem", sem))
                : await QueryRowsAsync(@"
                    SELECT 
                        a.*,
                        s.""TenHocSinh"",
                        s.""NgaySinh"",
                        s.""GioiTinh"",
                        l.""TenLop""
                    FROM ""SchoolYearAwards"" a
                    JOIN ""HocSinh"" s ON a.""ChildId"" = s.""Id""
                    LEFT JOIN ""Lop"" l ON a.""ClassId"" = l.""Id""
                    WHERE a.""ChildId"" = @cid AND a.""Status"" IN ('APPROVED', 'SUBMITTED')
                    ORDER BY CASE WHEN a.""Status"" = 'APPROVED' THEN 0 ELSE 1 END,
                             a.""ApprovedAt"" DESC NULLS LAST, a.""CreatedAt"" DESC
                    LIMIT 1
                ", ct, ("@cid", cGuid));

            return Ok(awardRows.Count > 0 ? awardRows[0] : null);
        }

        if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var clsGuid))
        {
            var students = await QueryRowsAsync(
                @"SELECT ""Id"", ""TenHocSinh"", ""NgaySinh"", ""GioiTinh"" FROM ""HocSinh"" WHERE ""LopId"" = @clsId ORDER BY ""TenHocSinh"" ASC",
                ct, ("@clsId", clsGuid));

            if (students.Count == 0)
            {
                return Ok(new
                {
                    classId,
                    schoolYear = sy,
                    semester = sem,
                    totalChildren = 0,
                    submitted = false,
                    approved = false,
                    awards = Array.Empty<object>()
                });
            }

            var attStats = await QueryRowsAsync(@"
                SELECT 
                    d.""HocSinhId"",
                    COUNT(*)::int as ""TotalDays"",
                    COUNT(CASE WHEN d.""TrangThai"" = 'Có mặt' OR d.""TrangThai"" LIKE '%Đi%' THEN 1 END)::int as ""PresentDays""
                FROM ""DiemDanh"" d
                JOIN ""HocSinh"" s ON d.""HocSinhId"" = s.""Id""
                WHERE s.""LopId"" = @clsId
                GROUP BY d.""HocSinhId""
            ", ct, ("@clsId", clsGuid));

            var attMap = new Dictionary<string, (int Total, int Present, double? Rate)>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in attStats)
            {
                var cid = Convert.ToString(r["HocSinhId"]) ?? "";
                var total = Convert.ToInt32(r["TotalDays"] ?? 0);
                var present = Convert.ToInt32(r["PresentDays"] ?? 0);
                double? rate = total > 0 ? Math.Round((double)present / total * 100.0, 1) : null;
                attMap[cid] = (total, present, rate);
            }

            // 1. Quá trình sức khỏe qua các Quý trong năm học
            var healthRows = await QueryRowsAsync(@"
                SELECT 
                    c.""HocSinhId"",
                    c.""CanNang"",
                    c.""ChieuCao"",
                    c.""NgayDo"",
                    c.""KetLuanTongThe"",
                    c.""TrangThaiTheTrang""
                FROM ""ChiSoSucKhoe"" c
                JOIN ""HocSinh"" s ON c.""HocSinhId"" = s.""Id""
                WHERE s.""LopId"" = @clsId
                ORDER BY c.""HocSinhId"", c.""NgayDo"" ASC
            ", ct, ("@clsId", clsGuid));

            var healthHistoryMap = new Dictionary<string, List<Dictionary<string, object?>>>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in healthRows)
            {
                var cid = Convert.ToString(r["HocSinhId"]) ?? "";
                if (!healthHistoryMap.TryGetValue(cid, out var hList))
                {
                    hList = new List<Dictionary<string, object?>>();
                    healthHistoryMap[cid] = hList;
                }
                hList.Add(r);
            }

            // 2. Quá trình đánh giá hoạt động xuyên suốt cả năm học
            var actStats = await QueryRowsAsync(@"
                SELECT 
                    a.""ChildId"",
                    COUNT(*)::int as ""TotalAssessments"",
                    COUNT(CASE WHEN a.""Result"" = true THEN 1 END)::int as ""PassedAssessments""
                FROM ""ChildDevelopmentAssessments"" a
                JOIN ""HocSinh"" s ON a.""ChildId"" = s.""Id""
                WHERE s.""LopId"" = @clsId
                GROUP BY a.""ChildId""
            ", ct, ("@clsId", clsGuid));

            var actMap = new Dictionary<string, (int Total, int Passed, double? Rate)>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in actStats)
            {
                var cid = Convert.ToString(r["ChildId"]) ?? "";
                var tot = Convert.ToInt32(r["TotalAssessments"] ?? 0);
                var pas = Convert.ToInt32(r["PassedAssessments"] ?? 0);
                double? rate = tot > 0 ? Math.Round((double)pas / tot * 100.0, 1) : null;
                actMap[cid] = (tot, pas, rate);
            }

            if (actMap.Count == 0)
            {
                try
                {
                    var oldActStats = await QueryRowsAsync(@"
                        SELECT 
                            a.""ChildId"",
                            COUNT(*)::int as ""TotalAssessments"",
                            COUNT(CASE WHEN a.""Score"" >= 2 THEN 1 END)::int as ""PassedAssessments""
                        FROM ""Assessments"" a
                        JOIN ""HocSinh"" s ON a.""ChildId"" = s.""Id""
                        WHERE s.""LopId"" = @clsId
                        GROUP BY a.""ChildId""
                    ", ct, ("@clsId", clsGuid));
                    foreach (var r in oldActStats)
                    {
                        var cid = Convert.ToString(r["ChildId"]) ?? "";
                        var tot = Convert.ToInt32(r["TotalAssessments"] ?? 0);
                        var pas = Convert.ToInt32(r["PassedAssessments"] ?? 0);
                        double? rate = tot > 0 ? Math.Round((double)pas / tot * 100.0, 1) : null;
                        actMap[cid] = (tot, pas, rate);
                    }
                }
                catch { }
            }

            var fcmRows = await QueryRowsAsync(@"
                SELECT DISTINCT ON (""ChildId"")
                    ""ChildId"",
                    ""ClusterId"",
                    ""ClusterName""
                FROM ""ChildFCMHistory""
                WHERE ""ClassId"" = @clsId
                ORDER BY ""ChildId"", ""CreatedAt"" DESC
            ", ct, ("@clsId", clsGuid));

            var fcmMap = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in fcmRows)
            {
                var cid = Convert.ToString(r["ChildId"]) ?? "";
                fcmMap[cid] = r;
            }

            var existingAwards = await QueryRowsAsync(@"
                SELECT * FROM ""SchoolYearAwards"" 
                WHERE ""ClassId"" = @clsId AND ""SchoolYear"" = @sy AND ""Semester"" = @sem
            ", ct, ("@clsId", clsGuid), ("@sy", sy), ("@sem", sem));

            var awardMap = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in existingAwards)
            {
                var cid = Convert.ToString(a["ChildId"]) ?? "";
                awardMap[cid] = a;
            }

            var list = students.Select(s =>
            {
                var cId = Convert.ToString(s["Id"]) ?? "";
                awardMap.TryGetValue(cId, out var existing);

                // Tiêu chí 1: Chuyên cần cả năm (%)
                var hasAtt = attMap.TryGetValue(cId, out var attInfo);
                var attRate = hasAtt ? attInfo.Rate : null;
                var totalDays = hasAtt ? attInfo.Total : 0;
                var presentDays = hasAtt ? attInfo.Present : 0;
                var attendanceText = hasAtt && totalDays > 0
                    ? $"{attRate}% ({presentDays}/{totalDays} ngày)"
                    : "Chưa có điểm danh";

                // Tiêu chí 2: Sức khỏe qua các lần khám định kỳ ở các quý
                healthHistoryMap.TryGetValue(cId, out var childHealthRecords);
                childHealthRecords ??= new List<Dictionary<string, object?>>();

                var quarterlyHealth = new List<object>();
                int normalQuartersCount = 0;
                int totalQuartersCount = childHealthRecords.Count;
                string latestHealthStatus = "Chưa có dữ liệu khám";
                bool isHealthNormal = false;

                for (int i = 0; i < childHealthRecords.Count; i++)
                {
                    var hRec = childHealthRecords[i];
                    var kl = Convert.ToString(hRec["KetLuanTongThe"]) ?? "";
                    var weight = Convert.ToDouble(hRec["CanNang"] ?? 0);
                    var height = Convert.ToDouble(hRec["ChieuCao"] ?? 0);
                    var bmi = height > 0 ? weight / Math.Pow(height / 100.0, 2) : 15.5;
                    var qNormal = string.IsNullOrWhiteSpace(kl)
                        ? (bmi >= 13.5 && bmi <= 18.5)
                        : (kl.Contains("bình thường", StringComparison.OrdinalIgnoreCase) || kl.Contains("cân đối", StringComparison.OrdinalIgnoreCase));
                    if (qNormal) normalQuartersCount++;

                    var qLabel = $"Quý {i + 1}";
                    if (hRec["NgayDo"] is DateTime d)
                    {
                        var m = d.Month;
                        if (m is 9 or 10) qLabel = "Quý 1 (Đầu năm)";
                        else if (m is 11 or 12) qLabel = "Quý 2 (Giữa kỳ 1)";
                        else if (m is 1 or 2 or 3) qLabel = "Quý 3 (Đầu kỳ 2)";
                        else if (m is 4 or 5) qLabel = "Quý 4 (Cuối năm)";
                    }

                    quarterlyHealth.Add(new
                    {
                        round = i + 1,
                        label = qLabel,
                        date = hRec["NgayDo"],
                        weight,
                        height,
                        conclusion = string.IsNullOrWhiteSpace(kl) ? (qNormal ? "Bình thường (WHO)" : "Cần theo dõi") : kl,
                        isNormal = qNormal
                    });

                    if (i == childHealthRecords.Count - 1)
                    {
                        latestHealthStatus = qNormal ? "Đạt chuẩn WHO" : (!string.IsNullOrWhiteSpace(kl) ? kl : "Cần theo dõi");
                        isHealthNormal = qNormal;
                    }
                }

                var healthStatus = existing != null && existing["HealthStatus"] != null
                    ? Convert.ToString(existing["HealthStatus"])!
                    : (totalQuartersCount > 0 ? $"{normalQuartersCount}/{totalQuartersCount} quý chuẩn WHO" : latestHealthStatus);

                // Tiêu chí 3: Hoạt động - Các lần đạt ở các hoạt động xuyên suốt cả năm trời
                var hasAct = actMap.TryGetValue(cId, out var actInfo);
                var actRate = hasAct ? actInfo.Rate : null;
                var totalActs = hasAct ? actInfo.Total : 0;
                var passedActs = hasAct ? actInfo.Passed : 0;
                var activityText = hasAct && totalActs > 0
                    ? $"{actRate}% ({passedActs}/{totalActs} lần đạt)"
                    : "Chưa có đánh giá hoạt động";

                // Ma trận 3 Tiêu chí Tiến trình (Chuyên cần % + Sức khỏe các quý + Hoạt động cả năm)
                string suggestedTitle;
                if (attRate == null && totalQuartersCount == 0 && totalActs == 0)
                {
                    suggestedTitle = "Chờ thêm dữ liệu";
                }
                else if (attRate >= 90.0 && normalQuartersCount >= 3 && (actRate == null || actRate >= 90.0))
                {
                    suggestedTitle = "Bé Vững Vàng Toàn Diện";
                }
                else if (attRate >= 90.0 && (normalQuartersCount >= 2 || isHealthNormal) && (actRate == null || actRate >= 80.0))
                {
                    suggestedTitle = "Bé Khỏe - Bé Ngoan";
                }
                else if (attRate >= 90.0 && (actRate == null || actRate >= 70.0))
                {
                    suggestedTitle = "Bé Chuyên Cần";
                }
                else if (attRate >= 80.0 && (actRate == null || actRate >= 75.0))
                {
                    suggestedTitle = "Bé Chăm Ngoan";
                }
                else
                {
                    suggestedTitle = "Bé Có Nhiều Tiến Bộ";
                }

                fcmMap.TryGetValue(cId, out var fcm);
                int? clusterId = fcm != null && fcm["ClusterId"] is int cidVal ? cidVal : null;
                var statusStr = existing != null && existing["Status"] != null ? Convert.ToString(existing["Status"])! : "DRAFT";

                return new
                {
                    id = existing != null ? existing["Id"] : null,
                    childId = s["Id"],
                    childName = s["TenHocSinh"],
                    gender = s["GioiTinh"],
                    birthDate = s["NgaySinh"],
                    totalDays,
                    presentDays,
                    attendanceRate = existing != null && existing["AttendanceRate"] != null ? Convert.ToDouble(existing["AttendanceRate"]) : attRate,
                    attendanceText,
                    healthStatus,
                    isHealthNormal,
                    normalQuartersCount,
                    totalQuartersCount,
                    quarterlyHealth,
                    totalAssessments = totalActs,
                    passedAssessments = passedActs,
                    activityPassRate = actRate,
                    activityText,
                    fcmClusterId = clusterId,
                    fcmClusterName = fcm != null ? fcm["ClusterName"] : null,
                    awardTitle = existing != null && existing["AwardTitle"] != null ? Convert.ToString(existing["AwardTitle"]) : "",
                    suggestedTitle,
                    teacherNote = existing != null && existing["TeacherNote"] != null ? Convert.ToString(existing["TeacherNote"]) : "",
                    status = statusStr,
                    certificateCode = existing != null ? existing["CertificateCode"] : null
                };
            }).ToList();

            return Ok(new
            {
                classId,
                schoolYear = sy,
                semester = sem,
                totalChildren = list.Count,
                submitted = list.Any(i => i.status is "SUBMITTED" or "APPROVED"),
                approved = list.Count > 0 && list.All(i => i.status == "APPROVED"),
                awards = list
            });
        }

        var allAwards = await QueryRowsAsync(@"
            SELECT 
                a.*,
                s.""TenHocSinh"",
                s.""GioiTinh"",
                l.""TenLop""
            FROM ""SchoolYearAwards"" a
            JOIN ""HocSinh"" s ON a.""ChildId"" = s.""Id""
            LEFT JOIN ""Lop"" l ON a.""ClassId"" = l.""Id""
            WHERE a.""SchoolYear"" = @sy AND a.""Semester"" = @sem
            ORDER BY l.""TenLop"" ASC, s.""TenHocSinh"" ASC
        ", ct, ("@sy", sy), ("@sem", sem));

        int CountTitle(string keyword) => allAwards.Count(a => (Convert.ToString(a["AwardTitle"]) ?? "").Contains(keyword, StringComparison.OrdinalIgnoreCase));

        var stats = new
        {
            totalAwards = allAwards.Count,
            beKhoeBeNgoan = CountTitle("Bé Khỏe"),
            beChamNgoan = CountTitle("Chăm Ngoan"),
            beChuyenCan = CountTitle("Chuyên Cần"),
            beTienBo = CountTitle("Tiến Bộ"),
            beTaiNang = CountTitle("Tài Năng"),
            approvedCount = allAwards.Count(a => Convert.ToString(a["Status"]) == "APPROVED"),
            pendingCount = allAwards.Count(a => Convert.ToString(a["Status"]) == "SUBMITTED")
        };

        return Ok(new
        {
            schoolYear = sy,
            semester = sem,
            stats,
            allAwards
        });
    }

    [HttpPost("api/development/year-end-awards")]
    [HttpPost("api/year-end-awards")]
    public async Task<IActionResult> PostYearEndAwards([FromBody] JsonElement body, CancellationToken ct)
    {
        string GetStr(string prop) =>
            body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

        var action = GetStr("action");
        var classIdStr = GetStr("classId");
        var schoolYear = GetStr("schoolYear");
        var adminUserIdStr = GetStr("adminUserId");

        var targetYear = string.IsNullOrWhiteSpace(schoolYear) ? "2026-2027" : schoolYear;
        var targetSemester = body.TryGetProperty("semester", out var sProp) && sProp.TryGetInt32(out var sVal) ? sVal : 0;

        if (action is "SAVE_CLASS" or "SUBMIT_CLASS")
        {
            if (!Guid.TryParse(classIdStr, out var clsGuid) ||
                !body.TryGetProperty("awardsList", out var listElem) ||
                listElem.ValueKind != JsonValueKind.Array ||
                listElem.GetArrayLength() == 0)
            {
                return BadRequest(new { error = "Thiếu dữ liệu danh sách khen thưởng." });
            }

            var items = listElem.EnumerateArray().ToList();
            if (action == "SUBMIT_CLASS")
            {
                var unselected = items.Count(item =>
                    !item.TryGetProperty("awardTitle", out var at) ||
                    at.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(at.GetString()));

                if (unselected > 0)
                {
                    return BadRequest(new
                    {
                        error = $"Vui lòng chọn danh hiệu chính thức cho tất cả {items.Count} học sinh trước khi trình duyệt."
                    });
                }
            }

            var status = action == "SUBMIT_CLASS" ? "SUBMITTED" : "DRAFT";

            foreach (var item in items)
            {
                if (!item.TryGetProperty("childId", out var cProp) || !Guid.TryParse(cProp.GetString(), out var cGuid))
                    continue;

                var awardTitle = item.TryGetProperty("awardTitle", out var at) && at.ValueKind == JsonValueKind.String ? at.GetString() : null;
                var suggestedTitle = item.TryGetProperty("suggestedTitle", out var st) && st.ValueKind == JsonValueKind.String ? st.GetString() : null;
                var healthStatus = item.TryGetProperty("healthStatus", out var hs) && hs.ValueKind == JsonValueKind.String ? hs.GetString() : "Chưa khám";
                var teacherNote = item.TryGetProperty("teacherNote", out var tn) && tn.ValueKind == JsonValueKind.String ? tn.GetString() : null;
                decimal? attRate = item.TryGetProperty("attendanceRate", out var ar) && ar.ValueKind == JsonValueKind.Number ? ar.GetDecimal() : null;

                await ExecuteAsync(@"
                    INSERT INTO ""SchoolYearAwards"" (
                        ""ChildId"", ""ClassId"", ""SchoolYear"", ""Semester"", ""AwardTitle"",
                        ""SuggestedTitle"", ""AttendanceRate"", ""HealthStatus"", ""TeacherNote"",
                        ""Status"", ""CreatedAt""
                    ) VALUES (@cid, @clsId, @sy, @sem, @title, @suggested, @att, @health, @note, @status, NOW())
                    ON CONFLICT (""ChildId"", ""SchoolYear"", ""Semester"") DO UPDATE SET
                        ""AwardTitle"" = EXCLUDED.""AwardTitle"",
                        ""SuggestedTitle"" = EXCLUDED.""SuggestedTitle"",
                        ""AttendanceRate"" = EXCLUDED.""AttendanceRate"",
                        ""HealthStatus"" = EXCLUDED.""HealthStatus"",
                        ""TeacherNote"" = EXCLUDED.""TeacherNote"",
                        ""Status"" = EXCLUDED.""Status""
                ", ct,
                    ("@cid", cGuid),
                    ("@clsId", clsGuid),
                    ("@sy", targetYear),
                    ("@sem", targetSemester),
                    ("@title", string.IsNullOrWhiteSpace(awardTitle) ? null : awardTitle),
                    ("@suggested", string.IsNullOrWhiteSpace(suggestedTitle) ? null : suggestedTitle),
                    ("@att", attRate),
                    ("@health", healthStatus),
                    ("@note", string.IsNullOrWhiteSpace(teacherNote) ? null : teacherNote),
                    ("@status", status));
            }

            return Ok(new
            {
                success = true,
                message = action == "SUBMIT_CLASS"
                    ? "Đã trình duyệt danh sách khen thưởng lên Ban Giám Hiệu thành công!"
                    : "Đã lưu nháp bảng xét thi đua lớp thành công."
            });
        }

        if (action is "APPROVE_ALL" or "APPROVE_CLASS")
        {
            var filterSql = @"WHERE ""SchoolYear"" = @sy AND ""Semester"" = @sem";
            var paramList = new List<(string, object?)> { ("@sy", targetYear), ("@sem", targetSemester) };

            if (action == "APPROVE_CLASS" && Guid.TryParse(classIdStr, out var clsGuid))
            {
                filterSql += @" AND ""ClassId"" = @clsId";
                paramList.Add(("@clsId", clsGuid));
            }

            var submittedRows = await QueryRowsAsync($@"SELECT ""Id"", ""ChildId"" FROM ""SchoolYearAwards"" {filterSql}", ct, paramList.ToArray());
            Guid? approvedByGuid = Guid.TryParse(adminUserIdStr, out var admGuid) ? admGuid : GetAuthenticatedUserGuid();
            var yearSuffix = targetYear.Length >= 4 ? targetYear[^4..] : targetYear;

            var approvedCount = 0;
            for (int i = 0; i < submittedRows.Count; i++)
            {
                var rowId = submittedRows[i]["Id"];
                var certCode = $"GK-{yearSuffix}-{(i + 1):D4}";

                await ExecuteAsync(@"
                    UPDATE ""SchoolYearAwards""
                    SET 
                        ""Status"" = 'APPROVED',
                        ""CertificateCode"" = @cert,
                        ""ApprovedBy"" = @by,
                        ""ApprovedAt"" = NOW()
                    WHERE ""Id"" = @id
                ", ct, ("@cert", certCode), ("@by", approvedByGuid), ("@id", rowId));
                approvedCount++;
            }

            return Ok(new
            {
                success = true,
                message = $"Đã phê duyệt và cấp mã Giấy Khen chính thức cho {approvedCount} học sinh!",
                approvedCount
            });
        }

        return BadRequest(new { error = "Hành động không hợp lệ." });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 5.5. ACTIVITY CRITERIA (Tiêu chí riêng cho từng hoạt động giáo dục)
    // ─────────────────────────────────────────────────────────────────────────

    private async Task EnsureActivityCriteriaTableAsync(CancellationToken ct)
    {
        await ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS ""ActivityCriteria"" (
                ""Id"" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                ""ActivityId"" UUID NOT NULL,
                ""Code"" VARCHAR(64) NOT NULL,
                ""Name"" VARCHAR(300) NOT NULL,
                ""Description"" TEXT,
                ""ObservationGuide"" TEXT,
                ""SortOrder"" INT DEFAULT 1,
                ""CreatedAt"" TIMESTAMP WITHOUT TIME ZONE DEFAULT NOW()
            );
            CREATE INDEX IF NOT EXISTS ""IX_ActivityCriteria_ActivityId"" ON ""ActivityCriteria"" (""ActivityId"");
        ", ct);
    }

    private async Task<List<Dictionary<string, object?>>> SeedDefaultCriteriaForActivityAsync(
        Guid actGuid, string actName, CancellationToken ct)
    {
        var lower = actName.ToLower();
        var criteriaToInsert = new List<(string Code, string Name, string Desc, string Guide)>();

        if (lower.Contains("đếm") || lower.Contains("toán") || lower.Contains("số") || lower.Contains("hình") || lower.Contains("lượng"))
        {
            criteriaToInsert.Add(("TC1", "Nhận biết chữ số và hình khối cơ bản", "Bé nhận biết chữ số, đối tượng và hình dạng chính xác theo yêu cầu bài học.", "Quan sát khả năng chỉ tay và đọc to tên số/hình của trẻ."));
            criteriaToInsert.Add(("TC2", "Kỹ năng đếm tuần tự và xếp tương ứng", "Bé đếm tuần tự từ trái sang phải, không nhảy cóc hoặc bỏ sót đối tượng.", "Theo dõi ngón tay chỉ và nhịp đếm của bé."));
            criteriaToInsert.Add(("TC3", "Tư duy so sánh số lượng nhiều hơn - ít hơn", "Bé phân biệt và diễn đạt được nhóm đối tượng nhiều hơn, ít hơn hoặc bằng nhau.", "Kiểm tra câu trả lời khi cô hỏi nhóm nào nhiều hơn."));
            criteriaToInsert.Add(("TC4", "Tự giác hoàn thành bài tập và giữ gìn đồ dùng", "Bé chủ động làm bài, biết thu dọn đồ dùng học tập gọn gàng sau giờ học.", "Quan sát thái độ kết thúc giờ học."));
        }
        else if (lower.Contains("chuyện") || lower.Contains("thơ") || lower.Contains("chữ") || lower.Contains("văn học") || lower.Contains("kể"))
        {
            criteriaToInsert.Add(("TC1", "Nhớ tên tác phẩm và nhân vật chính", "Bé nhớ tên truyện/thơ, tên các nhân vật và diễn biến chính của bài học.", "Quan sát độ tập trung khi nghe cô kể chuyện."));
            criteriaToInsert.Add(("TC2", "Phát âm rõ ràng và diễn đạt mạch lạc", "Bé nói trọn câu, phát âm chuẩn tiếng Việt, tự tin trả lời.", "Lắng nghe câu trả lời đàm thoại của bé."));
            criteriaToInsert.Add(("TC3", "Cảm thụ và hiểu ý nghĩa bài học", "Bé hiểu bài học đạo đức, biết yêu quý nhân vật tốt, phê phán hành vi sai.", "Quan sát nét mặt và lời nhận xét của bé."));
            criteriaToInsert.Add(("TC4", "Hứng thú tham gia đóng vai và kể chuyện", "Bé mạnh dạn thể hiện giọng điệu, cử chỉ điệu bộ theo nhân vật.", "Ghi nhận mức độ xung phong tham gia."));
        }
        else if (lower.Contains("vẽ") || lower.Contains("nặn") || lower.Contains("xé dán") || lower.Contains("tạo hình") || lower.Contains("hát") || lower.Contains("nhạc") || lower.Contains("múa"))
        {
            criteriaToInsert.Add(("TC1", "Kỹ năng thao tác cầm bút / Cảm thụ âm nhạc", "Bé cầm bút đúng quy cách bằng 3 ngón tay / Vỗ tay đúng nhịp bài hát.", "Quan sát tư thế ngồi và cách cầm bút/dụng cụ."));
            criteriaToInsert.Add(("TC2", "Sáng tạo trong thể hiện sản phẩm / vận động", "Bé tự chọn màu sắc, bố cục tranh hài hòa hoặc thể hiện điệu múa sáng tạo.", "Đánh giá tính độc đáo của sản phẩm/tiết mục."));
            criteriaToInsert.Add(("TC3", "Kiên trì hoàn thiện sản phẩm đến cùng", "Bé kiên nhẫn thực hiện trọn vẹn bức vẽ / bài nặn trong giờ học.", "Quan sát mức độ tập trung hoàn thành."));
            criteriaToInsert.Add(("TC4", "Giữ gìn vệ sinh và chia sẻ cảm xúc sản phẩm", "Bé giữ sạch bàn học, quần áo và biết giới thiệu tranh của mình với bạn.", "Kiểm tra góc học tập sau giờ tạo hình."));
        }
        else if (lower.Contains("thể dục") || lower.Contains("vận động") || lower.Contains("bật") || lower.Contains("chạy") || lower.Contains("ném") || lower.Contains("bóng"))
        {
            criteriaToInsert.Add(("TC1", "Tư thế chuẩn bị đúng kỹ thuật thể dục", "Bé đứng đúng vạch xuất phát, tư thế tay chân chuẩn theo hiệu lệnh của cô.", "Quan sát tư thế trước khi thực hiện hiệu lệnh."));
            criteriaToInsert.Add(("TC2", "Thực hiện động tác dứt khoát, khéo léo", "Bé vận động chuẩn xác, giữ thăng bằng tốt, tiếp đất nhẹ nhàng bằng mũi bàn chân.", "Đánh giá biên độ và sự khéo léo của động tác."));
            criteriaToInsert.Add(("TC3", "Sức bền thể lực và phản xạ vận động", "Bé duy trì nhịp thở đều, tham gia nhiệt tình hết các lượt bài tập.", "Quan sát sắc thái thể lực của trẻ."));
            criteriaToInsert.Add(("TC4", "Tuân thủ luật chơi và tinh thần đồng đội", "Bé biết chờ đến lượt, không xô đẩy bạn bè, biết phối hợp nhóm.", "Theo dõi hành vi trong trò chơi tập thể."));
        }
        else
        {
            criteriaToInsert.Add(("TC1", "Kỹ năng thao tác và thực hiện nhiệm vụ", "Bé nắm vững và thực hiện đúng các bước theo hướng dẫn của giáo viên.", "Quan sát từng bước thực hiện của bé."));
            criteriaToInsert.Add(("TC2", "Khả năng tương tác và hợp tác với bạn", "Bé biết phối hợp, chia sẻ đồ chơi/học liệu với bạn cùng nhóm.", "Theo dõi thái độ hòa đồng của bé."));
            criteriaToInsert.Add(("TC3", "Thái độ tích cực, chủ động trong giờ học", "Bé tập trung, hứng thú lắng nghe và tham gia sôi nổi vào bài dạy.", "Quan sát mức độ tập trung của bé."));
            criteriaToInsert.Add(("TC4", "Vận dụng kiến thức vào nền nếp hàng ngày", "Bé biết tự giác thực hiện và có ý thức giữ gìn vệ sinh chung của lớp.", "Đánh giá hành vi tự lập của bé."));
        }

        int order = 1;
        foreach (var (code, name, desc, guide) in criteriaToInsert)
        {
            await ExecuteAsync(@"
                INSERT INTO ""ActivityCriteria"" (""ActivityId"", ""Code"", ""Name"", ""Description"", ""ObservationGuide"", ""SortOrder"")
                VALUES (@actId, @code, @name, @desc, @guide, @order)
            ", ct, ("@actId", actGuid), ("@code", code), ("@name", name), ("@desc", desc), ("@guide", guide), ("@order", order++));
        }

        return await QueryRowsAsync(@"
            SELECT ""Id"", ""ActivityId"", ""Code"", ""Name"", ""Description"", ""ObservationGuide"", ""SortOrder""
            FROM ""ActivityCriteria""
            WHERE ""ActivityId"" = @actId
            ORDER BY ""SortOrder"" ASC
        ", ct, ("@actId", actGuid));
    }

    [HttpGet("api/development/activities-with-criteria")]
    [HttpGet("api/activities-with-criteria")]
    public async Task<IActionResult> GetActivitiesWithCriteria(
        [FromQuery] string? classId,
        [FromQuery] string? scope,
        CancellationToken ct)
    {
        await EnsureActivityCriteriaTableAsync(ct);

        var whereClauses = new List<string> { @"a.""IsActive"" = true" };
        var queryParams = new List<(string Name, object? Value)>();

        if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var clsGuid))
        {
            whereClauses.Add(@"(a.""LopId"" = @clsId OR a.""Scope"" = 'SCHOOL' OR a.""LopId"" IS NULL)");
            queryParams.Add(("@clsId", clsGuid));
        }
        else if (string.Equals(scope, "SCHOOL", StringComparison.OrdinalIgnoreCase))
        {
            whereClauses.Add(@"(a.""Scope"" = 'SCHOOL' OR a.""LopId"" IS NULL)");
        }
        else if (string.Equals(scope, "CLASS", StringComparison.OrdinalIgnoreCase))
        {
            whereClauses.Add(@"(a.""Scope"" = 'CLASS' AND a.""LopId"" IS NOT NULL)");
        }

        var whereSql = "WHERE " + string.Join(" AND ", whereClauses);

        var acts = await QueryRowsAsync($@"
            SELECT 
                a.""Id"", a.""Code"", a.""Name"", a.""Description"", a.""Instructions"", 
                a.""MinAgeMonths"", a.""MaxAgeMonths"", a.""IsActive"",
                COALESCE(a.""Scope"", 'SCHOOL') as ""Scope"",
                a.""LopId"",
                COALESCE(l.""TenLop"", '') as ""TenLop"",
                COALESCE(a.""DomainCode"", 'GDMN-PHYSICAL') as ""DomainCode"",
                COALESCE(a.""DomainName"", 'Thể chất') as ""DomainName""
            FROM ""Activities"" a
            LEFT JOIN ""Lop"" l ON a.""LopId"" = l.""Id""
            {whereSql}
            ORDER BY CASE WHEN a.""Scope"" = 'SCHOOL' THEN 0 ELSE 1 END, a.""Name"" ASC
        ", ct, queryParams.ToArray());

        var allCriteria = await QueryRowsAsync(@"
            SELECT ""Id"", ""ActivityId"", ""Code"", ""Name"", ""Description"", ""ObservationGuide"", ""SortOrder""
            FROM ""ActivityCriteria""
            ORDER BY ""SortOrder"" ASC, ""Code"" ASC
        ", ct);

        var critByAct = allCriteria.GroupBy(c => Convert.ToString(c["ActivityId"]) ?? "")
                                   .ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<object>();
        foreach (var a in acts)
        {
            var actId = Convert.ToString(a["Id"]) ?? "";
            var actName = Convert.ToString(a["Name"]) ?? "";
            var actCode = Convert.ToString(a["Code"]) ?? "";
            var desc = Convert.ToString(a["Description"]) ?? "";
            var actScope = Convert.ToString(a["Scope"]) ?? "SCHOOL";
            var lopId = a["LopId"];
            var tenLop = Convert.ToString(a["TenLop"]) ?? "";
            var dCode = Convert.ToString(a["DomainCode"]) ?? "GDMN-PHYSICAL";
            var dName = Convert.ToString(a["DomainName"]) ?? "Thể chất";

            if (!critByAct.TryGetValue(actId, out var crits) || crits.Count == 0)
            {
                if (Guid.TryParse(actId, out var gAct))
                {
                    crits = await SeedDefaultCriteriaForActivityAsync(gAct, actName, ct);
                }
                else
                {
                    crits = new List<Dictionary<string, object?>>();
                }
            }

            result.Add(new
            {
                id = actId,
                code = actCode,
                name = actName,
                description = desc,
                scope = actScope,
                classId = lopId,
                className = tenLop,
                domainCode = dCode,
                domainName = dName,
                criteria = crits.Select(c => new
                {
                    id = Convert.ToString(c["Id"]),
                    code = Convert.ToString(c["Code"]),
                    name = Convert.ToString(c["Name"]),
                    description = Convert.ToString(c["Description"]),
                    observationGuide = Convert.ToString(c["ObservationGuide"])
                }).ToList()
            });
        }

        return Ok(result);
    }

    [HttpPost("api/development/activities")]
    [HttpPost("api/activities")]
    public async Task<IActionResult> CreateActivity([FromBody] JsonElement body, CancellationToken ct)
    {
        string GetStr(string prop) => body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString().Trim() : string.Empty;

        var name = GetStr("name");
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { error = "Vui lòng nhập tên hoạt động rèn luyện." });

        var scope = GetStr("scope");
        if (string.IsNullOrWhiteSpace(scope)) scope = "SCHOOL";

        Guid? lopId = null;
        var classIdStr = GetStr("classId");
        if (Guid.TryParse(classIdStr, out var cGuid))
        {
            lopId = cGuid;
            scope = "CLASS";
        }

        var domainCode = GetStr("domainCode");
        var domainName = GetStr("domainName");

        if (string.IsNullOrWhiteSpace(domainCode) || string.IsNullOrWhiteSpace(domainName))
        {
            var domain = GetStr("domain");
            if (domain.Contains("nhận thức", StringComparison.OrdinalIgnoreCase) || domain.Contains("cog", StringComparison.OrdinalIgnoreCase))
            {
                domainCode = "GDMN-COGNITION";
                domainName = "Nhận thức";
            }
            else if (domain.Contains("ngôn ngữ", StringComparison.OrdinalIgnoreCase) || domain.Contains("lang", StringComparison.OrdinalIgnoreCase))
            {
                domainCode = "GDMN-LANGUAGE";
                domainName = "Ngôn ngữ";
            }
            else if (domain.Contains("tình cảm", StringComparison.OrdinalIgnoreCase) || domain.Contains("xã hội", StringComparison.OrdinalIgnoreCase) || domain.Contains("soc", StringComparison.OrdinalIgnoreCase))
            {
                domainCode = "GDMN-SOCIAL-EMOTIONAL";
                domainName = "Tình cảm - Xã hội";
            }
            else if (domain.Contains("thẩm m", StringComparison.OrdinalIgnoreCase) || domain.Contains("aes", StringComparison.OrdinalIgnoreCase))
            {
                domainCode = "GDMN-AESTHETIC";
                domainName = "Thẩm mỹ";
            }
            else
            {
                domainCode = "GDMN-PHYSICAL";
                domainName = "Thể chất";
            }
        }

        var code = GetStr("code");
        if (string.IsNullOrWhiteSpace(code))
        {
            var prefix = domainCode switch
            {
                "GDMN-COGNITION" => "GDMN-ACT-PTNT",
                "GDMN-LANGUAGE" => "GDMN-ACT-PTNN",
                "GDMN-SOCIAL-EMOTIONAL" => "GDMN-ACT-PTTCXH",
                "GDMN-AESTHETIC" => "GDMN-ACT-PTTM",
                _ => "GDMN-ACT-PTTC"
            };
            code = $"{prefix}-{DateTime.UtcNow:MMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpper()}";
        }

        var desc = GetStr("description");
        var instructions = GetStr("instructions");
        int minAge = body.TryGetProperty("minAgeMonths", out var mi) && mi.TryGetInt32(out var miVal) ? miVal : 18;
        int maxAge = body.TryGetProperty("maxAgeMonths", out var ma) && ma.TryGetInt32(out var maVal) ? maVal : 72;
        var newId = Guid.NewGuid();

        await ExecuteAsync(@"
            INSERT INTO ""Activities"" (
                ""Id"", ""Code"", ""Name"", ""Description"", ""Instructions"", ""MinAgeMonths"", ""MaxAgeMonths"",
                ""IsActive"", ""Scope"", ""LopId"", ""DomainCode"", ""DomainName"", ""CreatedAt""
            ) VALUES (
                @id, @code, @name, @desc, @instructions, @minAge, @maxAge,
                true, @scope, @lopId, @dCode, @dName, NOW()
            )
        ", ct, 
        ("@id", newId), ("@code", code), ("@name", name), ("@desc", desc), ("@instructions", instructions),
        ("@minAge", minAge), ("@maxAge", maxAge), ("@scope", scope), ("@lopId", (object?)lopId ?? DBNull.Value),
        ("@dCode", domainCode), ("@dName", domainName));

        var crits = await SeedDefaultCriteriaForActivityAsync(newId, name, ct);

        return Ok(new
        {
            id = newId,
            code,
            name,
            description = desc,
            scope,
            classId = lopId,
            domainCode,
            domainName,
            criteria = crits
        });
    }

    [HttpDelete("api/development/activities/{id:guid}")]
    [HttpDelete("api/activities/{id:guid}")]
    public async Task<IActionResult> DeleteActivity(Guid id, CancellationToken ct)
    {
        await ExecuteAsync(@"UPDATE ""Activities"" SET ""IsActive"" = false WHERE ""Id"" = @id", ct, ("@id", id));
        return Ok(new { success = true, message = "Đã ẩn hoạt động thành công." });
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 6. CLASS REPORTS & AGGREGATION (/api/development/class-reports & /api/class-reports)
    // ─────────────────────────────────────────────────────────────────────────

    private async Task EnsureClassReportsTableAsync(CancellationToken ct)
    {
        await ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS ""ClassReports"" (
                ""Id"" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                ""ClassId"" UUID NOT NULL,
                ""SchoolYear"" VARCHAR(32) NOT NULL,
                ""Period"" VARCHAR(32) NOT NULL,
                ""ReportType"" VARCHAR(64) NOT NULL DEFAULT 'MONTHLY',
                ""Title"" VARCHAR(255) NOT NULL,
                ""TeacherId"" UUID,
                ""TeacherName"" VARCHAR(128),
                ""Status"" VARCHAR(32) NOT NULL DEFAULT 'DRAFT',
                ""MetricsSnapshot"" JSONB,
                ""TeacherNotes"" TEXT,
                ""TeacherProposals"" TEXT,
                ""AdminFeedback"" TEXT,
                ""SubmittedAt"" TIMESTAMPTZ,
                ""ReviewedAt"" TIMESTAMPTZ,
                ""ReviewedBy"" UUID,
                ""CreatedAt"" TIMESTAMPTZ DEFAULT NOW(),
                ""UpdatedAt"" TIMESTAMPTZ DEFAULT NOW()
            );

            DO $$ 
            BEGIN
                ALTER TABLE ""ClassReports"" ADD COLUMN IF NOT EXISTS ""ReportType"" VARCHAR(64) NOT NULL DEFAULT 'MONTHLY';
                IF EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'UQ_ClassReport_Class_Period') THEN
                    ALTER TABLE ""ClassReports"" DROP CONSTRAINT ""UQ_ClassReport_Class_Period"";
                END IF;
                IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'UQ_ClassReport_Class_Period_Type') THEN
                    ALTER TABLE ""ClassReports"" ADD CONSTRAINT ""UQ_ClassReport_Class_Period_Type"" UNIQUE (""ClassId"", ""SchoolYear"", ""Period"", ""ReportType"");
                END IF;
            END $$;
        ", ct);
    }

    [HttpGet("api/development/class-reports")]
    [HttpGet("api/class-reports")]
    public async Task<IActionResult> GetClassReport(
        [FromQuery] string? classId,
        [FromQuery] string? schoolYear,
        [FromQuery] string? period,
        [FromQuery] string? reportType,
        CancellationToken ct)
    {
        await EnsureClassReportsTableAsync(ct);
        var sy = string.IsNullOrWhiteSpace(schoolYear) ? "2026-2027" : schoolYear;
        var per = string.IsNullOrWhiteSpace(period) ? "thang_10" : period;
        var rType = string.IsNullOrWhiteSpace(reportType) ? "MONTHLY" : reportType;

        if (string.IsNullOrWhiteSpace(classId) || !Guid.TryParse(classId, out var clsGuid))
            return BadRequest(new { error = "Thiếu mã lớp học (classId)." });

        var rows = await QueryRowsAsync(@"
            SELECT 
                r.*,
                l.""TenLop"",
                k.""TenKhoi""
            FROM ""ClassReports"" r
            JOIN ""Lop"" l ON r.""ClassId"" = l.""Id""
            LEFT JOIN ""Khoi"" k ON l.""KhoiId"" = k.""Id""
            WHERE r.""ClassId"" = @clsId AND r.""SchoolYear"" = @sy AND r.""Period"" = @per AND r.""ReportType"" = @rt
            LIMIT 1
        ", ct, ("@clsId", clsGuid), ("@sy", sy), ("@per", per), ("@rt", rType));

        return Ok(rows.Count > 0 ? rows[0] : null);
    }

    [HttpGet("api/development/class-reports/all")]
    [HttpGet("api/class-reports/all")]
    public async Task<IActionResult> GetAllClassReports(
        [FromQuery] string? schoolYear,
        [FromQuery] string? period,
        [FromQuery] string? reportType,
        CancellationToken ct)
    {
        await EnsureClassReportsTableAsync(ct);
        var sy = string.IsNullOrWhiteSpace(schoolYear) ? "2026-2027" : schoolYear;
        var per = string.IsNullOrWhiteSpace(period) ? "thang_10" : period;
        var rType = string.IsNullOrWhiteSpace(reportType) ? "MONTHLY" : reportType;

        // Lấy tất cả các lớp trong trường để đối chiếu lớp nào đã nộp, lớp nào chưa
        var allClasses = await QueryRowsAsync(@"
            SELECT 
                l.""Id"", 
                l.""TenLop"", 
                l.""KhoiId"", 
                k.""TenKhoi"",
                l.""GiaoVienChuNhiemId"",
                s.""FullName"" AS ""TeacherFullName""
            FROM ""Lop"" l
            LEFT JOIN ""Khoi"" k ON l.""KhoiId"" = k.""Id""
            LEFT JOIN ""staff"" s ON l.""GiaoVienChuNhiemId"" = s.""StaffId"" OR l.""GiaoVienChuNhiemId"" = s.""UserId""
            ORDER BY k.""TenKhoi"" ASC, l.""TenLop"" ASC
        ", ct);

        var submittedReports = await QueryRowsAsync(@"
            SELECT 
                r.*,
                l.""TenLop"",
                k.""TenKhoi""
            FROM ""ClassReports"" r
            JOIN ""Lop"" l ON r.""ClassId"" = l.""Id""
            LEFT JOIN ""Khoi"" k ON l.""KhoiId"" = k.""Id""
            WHERE r.""SchoolYear"" = @sy AND r.""Period"" = @per AND r.""ReportType"" = @rt
        ", ct, ("@sy", sy), ("@per", per), ("@rt", rType));

        var repMap = new Dictionary<string, Dictionary<string, object?>>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in submittedReports)
        {
            var cId = Convert.ToString(r["ClassId"]) ?? "";
            repMap[cId] = r;
        }

        var classReportList = allClasses.Select(c =>
        {
            var cId = Convert.ToString(c["Id"]) ?? "";
            repMap.TryGetValue(cId, out var existingRep);

            return new
            {
                classId = c["Id"],
                className = c["TenLop"],
                gradeName = c["TenKhoi"],
                reportType = rType,
                hasSubmitted = existingRep != null && Convert.ToString(existingRep["Status"]) != "DRAFT",
                status = existingRep != null ? Convert.ToString(existingRep["Status"]) : "NOT_SUBMITTED",
                reportId = existingRep != null ? existingRep["Id"] : null,
                title = existingRep != null ? existingRep["Title"] : null,
                teacherName = existingRep != null && !string.IsNullOrWhiteSpace(Convert.ToString(existingRep["TeacherName"]))
                    ? existingRep["TeacherName"]
                    : (c.TryGetValue("TeacherFullName", out var tfn) ? tfn : null),
                submittedAt = existingRep != null ? existingRep["SubmittedAt"] : null,
                metricsSnapshot = existingRep != null ? existingRep["MetricsSnapshot"] : null,
                teacherNotes = existingRep != null ? existingRep["TeacherNotes"] : null,
                teacherProposals = existingRep != null ? existingRep["TeacherProposals"] : null,
                adminFeedback = existingRep != null ? existingRep["AdminFeedback"] : null
            };
        }).ToList();

        var totalClasses = allClasses.Count;
        var submittedCount = classReportList.Count(c => c.status is "SUBMITTED" or "APPROVED");
        var approvedCount = classReportList.Count(c => c.status == "APPROVED");

        return Ok(new
        {
            schoolYear = sy,
            period = per,
            reportType = rType,
            totalClasses,
            submittedCount,
            approvedCount,
            classes = classReportList
        });
    }

    private static (DateTime StartDate, DateTime EndDate) GetDateRangeForPeriod(string? period, string? schoolYear, string? reportType)
    {
        int startYear = 2026;
        int endYear = 2027;
        if (!string.IsNullOrWhiteSpace(schoolYear) && schoolYear.Contains('-'))
        {
            var parts = schoolYear.Split('-');
            if (int.TryParse(parts[0], out var sy)) startYear = sy;
            if (parts.Length > 1 && int.TryParse(parts[1], out var ey)) endYear = ey;
        }

        if (string.Equals(period, "cuoi_nam", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(reportType, "YEAR_END", StringComparison.OrdinalIgnoreCase))
        {
            return (new DateTime(startYear, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(endYear, 5, 31, 23, 59, 59, DateTimeKind.Utc));
        }

        return (period?.ToLowerInvariant()) switch
        {
            "thang_09" => (new DateTime(startYear, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(startYear, 9, 30, 23, 59, 59, DateTimeKind.Utc)),
            "thang_10" => (new DateTime(startYear, 10, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(startYear, 10, 31, 23, 59, 59, DateTimeKind.Utc)),
            "thang_11" => (new DateTime(startYear, 11, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(startYear, 11, 30, 23, 59, 59, DateTimeKind.Utc)),
            "thang_12" => (new DateTime(startYear, 12, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(startYear, 12, 31, 23, 59, 59, DateTimeKind.Utc)),
            "thang_01" => (new DateTime(endYear, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(endYear, 1, 31, 23, 59, 59, DateTimeKind.Utc)),
            "thang_02" => (new DateTime(endYear, 2, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(endYear, 2, DateTime.IsLeapYear(endYear) ? 29 : 28, 23, 59, 59, DateTimeKind.Utc)),
            "thang_03" => (new DateTime(endYear, 3, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(endYear, 3, 31, 23, 59, 59, DateTimeKind.Utc)),
            "thang_04" => (new DateTime(endYear, 4, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(endYear, 4, 30, 23, 59, 59, DateTimeKind.Utc)),
            "thang_05" => (new DateTime(endYear, 5, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(endYear, 5, 31, 23, 59, 59, DateTimeKind.Utc)),
            _ => (new DateTime(startYear, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(endYear, 5, 31, 23, 59, 59, DateTimeKind.Utc))
        };
    }

    [HttpGet("api/development/class-reports/auto-fill")]
    [HttpGet("api/class-reports/auto-fill")]
    public async Task<IActionResult> GetClassReportAutoFill(
        [FromQuery] string? classId,
        [FromQuery] string? schoolYear,
        [FromQuery] string? period,
        [FromQuery] string? reportType,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(classId) || !Guid.TryParse(classId, out var clsGuid))
            return BadRequest(new { error = "Thiếu mã lớp học (classId)." });

        var sy = string.IsNullOrWhiteSpace(schoolYear) ? "2026-2027" : schoolYear;
        var per = string.IsNullOrWhiteSpace(period) ? "thang_10" : period;
        var rType = string.IsNullOrWhiteSpace(reportType) ? "MONTHLY" : reportType;
        bool isYearEnd = string.Equals(rType, "YEAR_END", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(per, "cuoi_nam", StringComparison.OrdinalIgnoreCase);

        var (startDate, endDate) = GetDateRangeForPeriod(per, sy, rType);

        // 1. Sĩ số lớp
        var students = await QueryRowsAsync(@"
            SELECT ""Id"", ""TenHocSinh"", ""GioiTinh"", ""NgaySinh"" 
            FROM ""HocSinh"" 
            WHERE ""LopId"" = @clsId
            ORDER BY ""TenHocSinh"" ASC
        ", ct, ("@clsId", clsGuid));

        var totalStudents = students.Count;
        var maleCount = students.Count(s => string.Equals(Convert.ToString(s["GioiTinh"]), "Nam", StringComparison.OrdinalIgnoreCase));
        var femaleCount = students.Count(s => string.Equals(Convert.ToString(s["GioiTinh"]), "Nữ", StringComparison.OrdinalIgnoreCase));

        // 2. Chuyên cần (tính theo tháng hoặc cả năm nếu YEAR_END)
        var attStats = await QueryRowsAsync(@"
            SELECT 
                COUNT(*)::int as ""TotalAttendance"",
                COUNT(CASE WHEN d.""TrangThai"" = 'Có mặt' OR d.""TrangThai"" LIKE '%Đi%' THEN 1 END)::int as ""PresentDays"",
                COUNT(CASE WHEN d.""TrangThai"" LIKE '%phép%' AND d.""TrangThai"" NOT LIKE '%không%' THEN 1 END)::int as ""ExcusedDays"",
                COUNT(CASE WHEN d.""TrangThai"" LIKE '%không phép%' THEN 1 END)::int as ""UnexcusedDays""
            FROM ""DiemDanh"" d
            JOIN ""HocSinh"" s ON d.""HocSinhId"" = s.""Id""
            WHERE s.""LopId"" = @clsId AND d.""Ngay"" >= @startDate AND d.""Ngay"" <= @endDate
        ", ct, ("@clsId", clsGuid), ("@startDate", startDate), ("@endDate", endDate));

        var totalAtt = attStats.Count > 0 ? Convert.ToInt32(attStats[0]["TotalAttendance"] ?? 0) : 0;
        var presentDays = attStats.Count > 0 ? Convert.ToInt32(attStats[0]["PresentDays"] ?? 0) : 0;
        var excusedDays = attStats.Count > 0 ? Convert.ToInt32(attStats[0]["ExcusedDays"] ?? 0) : 0;
        var unexcusedDays = attStats.Count > 0 ? Convert.ToInt32(attStats[0]["UnexcusedDays"] ?? 0) : 0;
        double attendanceRate = totalAtt > 0 ? Math.Round((double)presentDays / totalAtt * 100.0, 1) : 0.0;

        // 3. Sức khỏe thể lực WHO
        var healthRows = await QueryRowsAsync(@"
            SELECT DISTINCT ON (c.""HocSinhId"")
                c.""HocSinhId"",
                c.""CanNang"",
                c.""ChieuCao"",
                c.""KetLuanTongThe"",
                c.""TrangThaiTheTrang""
            FROM ""ChiSoSucKhoe"" c
            JOIN ""HocSinh"" s ON c.""HocSinhId"" = s.""Id""
            WHERE s.""LopId"" = @clsId AND c.""NgayDo"" <= @endDate
            ORDER BY c.""HocSinhId"", c.""NgayDo"" DESC
        ", ct, ("@clsId", clsGuid), ("@endDate", endDate));

        var totalHealth = healthRows.Count;
        var normalHealthCount = 0;
        var malnutritionCount = 0;
        var overweightCount = 0;

        foreach (var h in healthRows)
        {
            var kl = Convert.ToString(h["KetLuanTongThe"]) ?? "";
            var weight = Convert.ToDouble(h["CanNang"] ?? 0);
            var height = Convert.ToDouble(h["ChieuCao"] ?? 0);
            var bmi = height > 0 ? weight / Math.Pow(height / 100.0, 2) : 15.5;

            if (kl.Contains("suy dinh dưỡng", StringComparison.OrdinalIgnoreCase) || kl.Contains("thấp còi", StringComparison.OrdinalIgnoreCase) || bmi < 13.5)
                malnutritionCount++;
            else if (kl.Contains("béo phì", StringComparison.OrdinalIgnoreCase) || kl.Contains("thừa cân", StringComparison.OrdinalIgnoreCase) || bmi > 18.5)
                overweightCount++;
            else
                normalHealthCount++;
        }

        // 4. Hoạt động & Các tiêu chí đạt
        var actStats = await QueryRowsAsync(@"
            SELECT 
                COUNT(DISTINCT a.""ActivityId"")::int as ""TotalActivities"",
                COUNT(*)::int as ""TotalEvaluations"",
                COUNT(CASE WHEN a.""Result"" = true THEN 1 END)::int as ""PassedEvaluations""
            FROM ""ChildDevelopmentAssessments"" a
            JOIN ""HocSinh"" s ON a.""ChildId"" = s.""Id""
            WHERE s.""LopId"" = @clsId AND a.""AssessedAt"" >= @startDate AND a.""AssessedAt"" <= @endDate
        ", ct, ("@clsId", clsGuid), ("@startDate", startDate), ("@endDate", endDate));

        var totalActivities = actStats.Count > 0 ? Convert.ToInt32(actStats[0]["TotalActivities"] ?? 0) : 0;
        var totalEvals = actStats.Count > 0 ? Convert.ToInt32(actStats[0]["TotalEvaluations"] ?? 0) : 0;
        var passedEvals = actStats.Count > 0 ? Convert.ToInt32(actStats[0]["PassedEvaluations"] ?? 0) : 0;
        double actPassRate = totalEvals > 0 ? Math.Round((double)passedEvals / totalEvals * 100.0, 1) : 0.0;

        // 5. Tiền ăn hoàn trả bán trú (45.000đ/ngày nghỉ có phép)
        var mealRefundAmount = excusedDays * 45000;

        // 6. Chi tiết từng học sinh trong lớp (Dùng cho mọi loại báo cáo chi tiết & xuất PDF)
        var allChildAtt = await QueryRowsAsync(@"
            SELECT 
                d.""HocSinhId"",
                COUNT(*)::int as ""TotalDays"",
                COUNT(CASE WHEN d.""TrangThai"" = 'Có mặt' OR d.""TrangThai"" LIKE '%Đi%' THEN 1 END)::int as ""PresentDays"",
                COUNT(CASE WHEN d.""TrangThai"" LIKE '%phép%' AND d.""TrangThai"" NOT LIKE '%không%' THEN 1 END)::int as ""ExcusedDays"",
                COUNT(CASE WHEN d.""TrangThai"" LIKE '%không phép%' THEN 1 END)::int as ""UnexcusedDays""
            FROM ""DiemDanh"" d
            JOIN ""HocSinh"" s ON d.""HocSinhId"" = s.""Id""
            WHERE s.""LopId"" = @clsId AND d.""Ngay"" >= @startDate AND d.""Ngay"" <= @endDate
            GROUP BY d.""HocSinhId""
        ", ct, ("@clsId", clsGuid), ("@startDate", startDate), ("@endDate", endDate));

        var attByChild = allChildAtt.ToDictionary(
            r => Convert.ToString(r["HocSinhId"]) ?? "",
            r => (
                Total: Convert.ToInt32(r["TotalDays"] ?? 0),
                Present: Convert.ToInt32(r["PresentDays"] ?? 0),
                Excused: Convert.ToInt32(r["ExcusedDays"] ?? 0),
                Unexcused: Convert.ToInt32(r["UnexcusedDays"] ?? 0)
            ));

        var allChildHealth = await QueryRowsAsync(@"
            SELECT 
                c.""HocSinhId"",
                c.""CanNang"",
                c.""ChieuCao"",
                c.""KetLuanTongThe"",
                c.""TrangThaiTheTrang"",
                c.""NgayDo""
            FROM ""ChiSoSucKhoe"" c
            JOIN ""HocSinh"" s ON c.""HocSinhId"" = s.""Id""
            WHERE s.""LopId"" = @clsId AND c.""NgayDo"" <= @endDate
            ORDER BY c.""HocSinhId"", c.""NgayDo"" ASC
        ", ct, ("@clsId", clsGuid), ("@endDate", endDate));

        var healthByChild = allChildHealth
            .GroupBy(r => Convert.ToString(r["HocSinhId"]) ?? "")
            .ToDictionary(
                g => g.Key,
                g => g.ToList()
            );

        var allChildActs = await QueryRowsAsync(@"
            SELECT 
                a.""ChildId"",
                COUNT(*)::int as ""TotalEvals"",
                COUNT(CASE WHEN a.""Result"" = true THEN 1 END)::int as ""PassedEvals""
            FROM ""ChildDevelopmentAssessments"" a
            JOIN ""HocSinh"" s ON a.""ChildId"" = s.""Id""
            WHERE s.""LopId"" = @clsId AND a.""AssessedAt"" >= @startDate AND a.""AssessedAt"" <= @endDate
            GROUP BY a.""ChildId""
        ", ct, ("@clsId", clsGuid), ("@startDate", startDate), ("@endDate", endDate));

        var actByChild = allChildActs.ToDictionary(
            r => Convert.ToString(r["ChildId"]) ?? "",
            r => (
                Total: Convert.ToInt32(r["TotalEvals"] ?? 0),
                Passed: Convert.ToInt32(r["PassedEvals"] ?? 0)
            ));

        var studentBoardingList = new List<object>();
        var studentHealthList = new List<object>();
        var studentAttendanceList = new List<object>();
        var studentActivityList = new List<object>();
        var yearEndAwardsList = new List<object>();

        foreach (var s in students)
        {
            var cid = Convert.ToString(s["Id"]) ?? "";
            var childName = Convert.ToString(s["TenHocSinh"]) ?? "Học sinh";
            var gender = Convert.ToString(s["GioiTinh"]) ?? "";
            var dob = Convert.ToString(s["NgaySinh"]) ?? "";

            // Attendance
            attByChild.TryGetValue(cid, out var cAtt);
            double childAttRate = cAtt.Total > 0 ? Math.Round((double)cAtt.Present / cAtt.Total * 100.0, 1) : 0.0;
            bool is5T = dob.Contains("2021") || dob.Contains("2020");

            studentAttendanceList.Add(new
            {
                childId = cid,
                childName,
                gender,
                dob,
                totalDays = cAtt.Total,
                presentDays = cAtt.Present,
                excusedDays = cAtt.Excused,
                unexcusedDays = cAtt.Unexcused,
                attendanceRate = childAttRate,
                is5YearsOld = is5T,
                universal5TQualified = !is5T || childAttRate >= 90.0,
                evaluation = childAttRate >= 90.0 ? "Đạt chuyên cần tốt" : (childAttRate >= 80.0 ? "Đạt mức trung bình" : "Cần phối hợp gia đình duy trì sĩ số")
            });

            // Boarding & refund
            studentBoardingList.Add(new
            {
                childId = cid,
                childName,
                gender,
                totalDays = cAtt.Total,
                presentDays = cAtt.Present,
                excusedDays = cAtt.Excused,
                unexcusedDays = cAtt.Unexcused,
                refundPerDay = 45000,
                refundAmount = cAtt.Excused * 45000,
                status = cAtt.Excused > 0 ? "Chờ quyết toán hoàn tiền" : "Không có hoàn trả"
            });

            // Health WHO
            healthByChild.TryGetValue(cid, out var cHealthList);
            var latestH = cHealthList?.LastOrDefault();
            var weight = latestH != null ? Convert.ToDouble(latestH["CanNang"] ?? 14.5) : 14.5;
            var height = latestH != null ? Convert.ToDouble(latestH["ChieuCao"] ?? 98.0) : 98.0;
            var kl = latestH != null ? Convert.ToString(latestH["KetLuanTongThe"]) ?? "" : "Bình thường";
            var bmi = height > 0 ? Math.Round(weight / Math.Pow(height / 100.0, 2), 1) : 15.5;

            string whoStatus = "Bình thường";
            string intervention = "Duy trì chế độ dinh dưỡng và vận động hợp lý";
            if (kl.Contains("suy dinh dưỡng", StringComparison.OrdinalIgnoreCase) || kl.Contains("thấp còi", StringComparison.OrdinalIgnoreCase) || bmi < 13.5)
            {
                whoStatus = "Suy dinh dưỡng thể nhẹ cân";
                intervention = "Bổ sung khẩu phần đạm, sữa vi chất và theo dõi cân đo hàng tháng";
            }
            else if (kl.Contains("béo phì", StringComparison.OrdinalIgnoreCase) || kl.Contains("thừa cân", StringComparison.OrdinalIgnoreCase) || bmi > 18.5)
            {
                whoStatus = "Thừa cân / Béo phì";
                intervention = "Hạn chế tinh bột đường, tăng cường hoạt động thể lực ngoài trời";
            }

            studentHealthList.Add(new
            {
                childId = cid,
                childName,
                gender,
                dob,
                weight,
                height,
                bmi,
                whoStatus,
                interventionPlan = intervention
            });

            // Activities
            actByChild.TryGetValue(cid, out var cAct);
            double childActRate = cAct.Total > 0 ? Math.Round((double)cAct.Passed / cAct.Total * 100.0, 1) : 0.0;
            studentActivityList.Add(new
            {
                childId = cid,
                childName,
                gender,
                activitiesTotal = cAct.Total,
                activitiesPassed = cAct.Passed,
                passRate = childActRate,
                remark = childActRate >= 85.0 ? "Tiếp thu nhanh, hoàn thành xuất sắc các mục tiêu hoạt động" : (childActRate >= 70.0 ? "Tham gia tốt, tích cực tương tác với cô và các bạn" : "Cần cô giáo hỗ trợ và động viên thêm trong các giờ học")
            });

            // Year-end awards calculation
            var quartersNormal = cHealthList != null ? cHealthList.Count(h =>
            {
                var hkl = Convert.ToString(h["KetLuanTongThe"]) ?? "";
                return !hkl.Contains("suy dinh dưỡng", StringComparison.OrdinalIgnoreCase) &&
                       !hkl.Contains("thấp còi", StringComparison.OrdinalIgnoreCase) &&
                       !hkl.Contains("béo phì", StringComparison.OrdinalIgnoreCase);
            }) : 0;
            var totalQuarters = cHealthList?.Count ?? 0;

            string suggestedAward;
            if (childAttRate >= 95.0 && quartersNormal >= 3 && childActRate >= 90.0)
                suggestedAward = "Bé Vững Vàng Toàn Diện";
            else if (childAttRate >= 90.0 && quartersNormal >= 2 && childActRate >= 85.0)
                suggestedAward = "Bé Khỏe - Bé Ngoan";
            else if (childAttRate >= 95.0)
                suggestedAward = "Bé Chuyên Cần";
            else if (childActRate >= 80.0)
                suggestedAward = "Bé Chăm Ngoan";
            else
                suggestedAward = "Bé Có Nhiều Tiến Bộ";

            yearEndAwardsList.Add(new
            {
                childId = cid,
                childName,
                attendanceRate = childAttRate,
                presentDays = cAtt.Present,
                totalAttendanceDays = cAtt.Total,
                quartersEvaluated = totalQuarters,
                quartersNormal,
                activityPassRate = childActRate,
                totalActivities = cAct.Total,
                passedActivities = cAct.Passed,
                suggestedAward
            });
        }

        return Ok(new
        {
            classId,
            schoolYear = sy,
            period = per,
            reportType = rType,
            metrics = new
            {
                totalStudents,
                maleCount,
                femaleCount,
                attendance = new
                {
                    totalAttendance = totalAtt,
                    presentDays,
                    excusedDays,
                    unexcusedDays,
                    attendanceRate
                },
                health = new
                {
                    totalHealth,
                    normalHealthCount,
                    malnutritionCount,
                    overweightCount,
                    normalRate = totalHealth > 0 ? Math.Round((double)normalHealthCount / totalHealth * 100.0, 1) : 0.0
                },
                activities = new
                {
                    totalActivities,
                    totalEvaluations = totalEvals,
                    passedEvaluations = passedEvals,
                    activityPassRate = actPassRate
                },
                boarding = new
                {
                    excusedAbsentDays = excusedDays,
                    refundPerDay = 45000,
                    totalRefundAmount = mealRefundAmount
                },
                studentBoardingList,
                studentHealthList,
                studentAttendanceList,
                studentActivityList,
                yearEndAwards = yearEndAwardsList
            }
        });
    }

    [HttpGet("api/development/class-reports/school-wide")]
    [HttpGet("api/class-reports/school-wide")]
    public async Task<IActionResult> GetSchoolWideReport(
        [FromQuery] string? schoolYear,
        [FromQuery] string? period,
        [FromQuery] string? reportType,
        CancellationToken ct)
    {
        await EnsureClassReportsTableAsync(ct);
        var sy = string.IsNullOrWhiteSpace(schoolYear) ? "2026-2027" : schoolYear;
        var per = string.IsNullOrWhiteSpace(period) ? "thang_10" : period;
        var rType = string.IsNullOrWhiteSpace(reportType) ? "MONTHLY" : reportType;
        var (startDate, endDate) = GetDateRangeForPeriod(per, sy, rType);

        // 1. Tổng hợp quy mô toàn trường
        var classes = await QueryRowsAsync(@"
            SELECT l.""Id"", l.""TenLop"", l.""KhoiId"", k.""TenKhoi""
            FROM ""Lop"" l
            LEFT JOIN ""Khoi"" k ON l.""KhoiId"" = k.""Id""
            ORDER BY k.""TenKhoi"" ASC, l.""TenLop"" ASC
        ", ct);

        var students = await QueryRowsAsync(@"
            SELECT s.""Id"", s.""GioiTinh"", s.""LopId"", k.""TenKhoi""
            FROM ""HocSinh"" s
            LEFT JOIN ""Lop"" l ON s.""LopId"" = l.""Id""
            LEFT JOIN ""Khoi"" k ON l.""KhoiId"" = k.""Id""
        ", ct);

        var totalStudents = students.Count;
        var maleCount = students.Count(s => string.Equals(Convert.ToString(s["GioiTinh"]), "Nam", StringComparison.OrdinalIgnoreCase));
        var femaleCount = students.Count(s => string.Equals(Convert.ToString(s["GioiTinh"]), "Nữ", StringComparison.OrdinalIgnoreCase));

        var gradeBreakdown = students
            .GroupBy(s => Convert.ToString(s["TenKhoi"]) ?? "Khác")
            .Select(g => new
            {
                gradeName = g.Key,
                studentCount = g.Count(),
                maleCount = g.Count(s => string.Equals(Convert.ToString(s["GioiTinh"]), "Nam", StringComparison.OrdinalIgnoreCase)),
                femaleCount = g.Count(s => string.Equals(Convert.ToString(s["GioiTinh"]), "Nữ", StringComparison.OrdinalIgnoreCase))
            }).ToList();

        // 2. Chuyên cần toàn trường & Phổ cập trẻ 5 tuổi
        var attStats = await QueryRowsAsync(@"
            SELECT 
                COUNT(*)::int as ""TotalAttendance"",
                COUNT(CASE WHEN d.""TrangThai"" = 'Có mặt' OR d.""TrangThai"" LIKE '%Đi%' THEN 1 END)::int as ""PresentDays"",
                COUNT(CASE WHEN d.""TrangThai"" LIKE '%phép%' AND d.""TrangThai"" NOT LIKE '%không%' THEN 1 END)::int as ""ExcusedDays"",
                COUNT(CASE WHEN d.""TrangThai"" LIKE '%không phép%' THEN 1 END)::int as ""UnexcusedDays""
            FROM ""DiemDanh"" d
            WHERE d.""Ngay"" >= @startDate AND d.""Ngay"" <= @endDate
        ", ct, ("@startDate", startDate), ("@endDate", endDate));

        var totalAtt = attStats.Count > 0 ? Convert.ToInt32(attStats[0]["TotalAttendance"] ?? 0) : 0;
        var presentDays = attStats.Count > 0 ? Convert.ToInt32(attStats[0]["PresentDays"] ?? 0) : 0;
        var excusedDays = attStats.Count > 0 ? Convert.ToInt32(attStats[0]["ExcusedDays"] ?? 0) : 0;
        var unexcusedDays = attStats.Count > 0 ? Convert.ToInt32(attStats[0]["UnexcusedDays"] ?? 0) : 0;
        double schoolAttRate = totalAtt > 0 ? Math.Round((double)presentDays / totalAtt * 100.0, 1) : 0.0;

        // Trẻ 5 tuổi (Khối Lá)
        var att5TStats = await QueryRowsAsync(@"
            SELECT 
                COUNT(*)::int as ""TotalAttendance5T"",
                COUNT(CASE WHEN d.""TrangThai"" = 'Có mặt' OR d.""TrangThai"" LIKE '%Đi%' THEN 1 END)::int as ""PresentDays5T""
            FROM ""DiemDanh"" d
            JOIN ""HocSinh"" s ON d.""HocSinhId"" = s.""Id""
            JOIN ""Lop"" l ON s.""LopId"" = l.""Id""
            JOIN ""Khoi"" k ON l.""KhoiId"" = k.""Id""
            WHERE (k.""TenKhoi"" ILIKE '%Lá%' OR k.""TenKhoi"" ILIKE '%5%')
              AND d.""Ngay"" >= @startDate AND d.""Ngay"" <= @endDate
        ", ct, ("@startDate", startDate), ("@endDate", endDate));

        var totalAtt5T = att5TStats.Count > 0 ? Convert.ToInt32(att5TStats[0]["TotalAttendance5T"] ?? 0) : 0;
        var present5T = att5TStats.Count > 0 ? Convert.ToInt32(att5TStats[0]["PresentDays5T"] ?? 0) : 0;
        double att5TRate = totalAtt5T > 0 ? Math.Round((double)present5T / totalAtt5T * 100.0, 1) : 0.0;

        // 3. Sức khỏe toàn trường
        var healthRows = await QueryRowsAsync(@"
            SELECT DISTINCT ON (c.""HocSinhId"")
                c.""HocSinhId"",
                c.""CanNang"",
                c.""ChieuCao"",
                c.""KetLuanTongThe"",
                k.""TenKhoi""
            FROM ""ChiSoSucKhoe"" c
            JOIN ""HocSinh"" s ON c.""HocSinhId"" = s.""Id""
            JOIN ""Lop"" l ON s.""LopId"" = l.""Id""
            LEFT JOIN ""Khoi"" k ON l.""KhoiId"" = k.""Id""
            WHERE c.""NgayDo"" <= @endDate
            ORDER BY c.""HocSinhId"", c.""NgayDo"" DESC
        ", ct, ("@endDate", endDate));

        var totalHealth = healthRows.Count;
        var normalHealthCount = 0;
        var malnutritionCount = 0;
        var overweightCount = 0;

        foreach (var h in healthRows)
        {
            var kl = Convert.ToString(h["KetLuanTongThe"]) ?? "";
            var weight = Convert.ToDouble(h["CanNang"] ?? 0);
            var height = Convert.ToDouble(h["ChieuCao"] ?? 0);
            var bmi = height > 0 ? weight / Math.Pow(height / 100.0, 2) : 15.5;

            if (kl.Contains("suy dinh dưỡng", StringComparison.OrdinalIgnoreCase) || kl.Contains("thấp còi", StringComparison.OrdinalIgnoreCase) || bmi < 13.5)
                malnutritionCount++;
            else if (kl.Contains("béo phì", StringComparison.OrdinalIgnoreCase) || kl.Contains("thừa cân", StringComparison.OrdinalIgnoreCase) || bmi > 18.5)
                overweightCount++;
            else
                normalHealthCount++;
        }

        // 4. Bán trú toàn trường
        var totalBoardingRefund = excusedDays * 45000;

        // 5. Tiến độ nộp báo cáo của các lớp
        var submittedReports = await QueryRowsAsync(@"
            SELECT ""ClassId"", ""Status"", ""SubmittedAt"", ""TeacherName""
            FROM ""ClassReports""
            WHERE ""SchoolYear"" = @sy AND ""Period"" = @per AND ""ReportType"" = @rt
        ", ct, ("@sy", sy), ("@per", per), ("@rt", rType));

        var subMap = submittedReports.ToDictionary(r => Convert.ToString(r["ClassId"]) ?? "", r => r);
        var submittedCount = submittedReports.Count(r => Convert.ToString(r["Status"]) is "SUBMITTED" or "APPROVED");
        var approvedCount = submittedReports.Count(r => Convert.ToString(r["Status"]) == "APPROVED");

        return Ok(new
        {
            schoolYear = sy,
            period = per,
            reportType = rType,
            overview = new
            {
                totalClasses = classes.Count,
                totalStudents,
                maleCount,
                femaleCount,
                gradeBreakdown,
                attendance = new
                {
                    totalAttendance = totalAtt,
                    presentDays,
                    excusedDays,
                    unexcusedDays,
                    attendanceRate = schoolAttRate,
                    attendanceRate5T = att5TRate,
                    universal5TQualified = att5TRate >= 95.0
                },
                health = new
                {
                    totalHealth,
                    normalHealthCount,
                    malnutritionCount,
                    overweightCount,
                    normalRate = totalHealth > 0 ? Math.Round((double)normalHealthCount / totalHealth * 100.0, 1) : 0.0,
                    malnutritionRate = totalHealth > 0 ? Math.Round((double)malnutritionCount / totalHealth * 100.0, 1) : 0.0
                },
                boarding = new
                {
                    totalExcusedDays = excusedDays,
                    refundPerDay = 45000,
                    totalRefundAmount = totalBoardingRefund
                },
                submissionProgress = new
                {
                    totalClasses = classes.Count,
                    submittedCount,
                    approvedCount,
                    pendingCount = classes.Count - submittedCount
                }
            }
        });
    }

    [HttpPost("api/development/class-reports")]
    [HttpPost("api/class-reports")]
    public async Task<IActionResult> PostClassReport([FromBody] JsonElement body, CancellationToken ct)
    {
        await EnsureClassReportsTableAsync(ct);

        string GetStr(string prop) =>
            body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

        var action = GetStr("action"); // "SAVE_DRAFT", "SUBMIT_REPORT", "APPROVE_REPORT", "REQUEST_REVISION"
        var classIdStr = GetStr("classId");
        var schoolYear = GetStr("schoolYear");
        var period = GetStr("period");
        var reportType = GetStr("reportType");
        var title = GetStr("title");
        var teacherName = GetStr("teacherName");
        var teacherNotes = GetStr("teacherNotes");
        var teacherProposals = GetStr("teacherProposals");
        var adminFeedback = GetStr("adminFeedback");

        if (string.IsNullOrWhiteSpace(schoolYear)) schoolYear = "2026-2027";
        if (string.IsNullOrWhiteSpace(period)) period = "thang_10";
        if (string.IsNullOrWhiteSpace(reportType)) reportType = "MONTHLY";

        if (string.IsNullOrWhiteSpace(classIdStr) || !Guid.TryParse(classIdStr, out var clsGuid))
            return BadRequest(new { error = "Thiếu mã lớp học (classId)." });

        var teacherGuid = GetAuthenticatedUserGuid();
        var metricsJson = body.TryGetProperty("metricsSnapshot", out var mElem) ? mElem.GetRawText() : "{}";

        if (action is "SAVE_DRAFT" or "SUBMIT_REPORT")
        {
            var status = action == "SUBMIT_REPORT" ? "SUBMITTED" : "DRAFT";
            DateTime? submittedAt = action == "SUBMIT_REPORT" ? DateTime.UtcNow : null;

            await ExecuteAsync(@"
                INSERT INTO ""ClassReports"" (
                    ""ClassId"", ""SchoolYear"", ""Period"", ""ReportType"", ""Title"",
                    ""TeacherId"", ""TeacherName"", ""Status"", ""MetricsSnapshot"",
                    ""TeacherNotes"", ""TeacherProposals"", ""SubmittedAt"", ""UpdatedAt""
                ) VALUES (
                    @clsId, @sy, @per, @rt, @title,
                    @tId, @tName, @status, @metrics::jsonb,
                    @notes, @proposals, @subAt, NOW()
                )
                ON CONFLICT (""ClassId"", ""SchoolYear"", ""Period"", ""ReportType"") DO UPDATE SET
                    ""Title"" = EXCLUDED.""Title"",
                    ""TeacherName"" = EXCLUDED.""TeacherName"",
                    ""Status"" = EXCLUDED.""Status"",
                    ""MetricsSnapshot"" = EXCLUDED.""MetricsSnapshot"",
                    ""TeacherNotes"" = EXCLUDED.""TeacherNotes"",
                    ""TeacherProposals"" = EXCLUDED.""TeacherProposals"",
                    ""SubmittedAt"" = COALESCE(EXCLUDED.""SubmittedAt"", ""ClassReports"".""SubmittedAt""),
                    ""UpdatedAt"" = NOW()
            ", ct,
                ("@clsId", clsGuid),
                ("@sy", schoolYear),
                ("@per", period),
                ("@rt", reportType),
                ("@title", string.IsNullOrWhiteSpace(title) ? $"Báo cáo lớp - Kỳ {period}" : title),
                ("@tId", teacherGuid),
                ("@tName", string.IsNullOrWhiteSpace(teacherName) ? "Giáo viên chủ nhiệm" : teacherName),
                ("@status", status),
                ("@metrics", metricsJson),
                ("@notes", teacherNotes),
                ("@proposals", teacherProposals),
                ("@subAt", submittedAt));

            return Ok(new
            {
                success = true,
                status,
                message = action == "SUBMIT_REPORT"
                    ? "Đã gửi Báo cáo lớp về Ban Giám Hiệu thành công!"
                    : "Đã lưu nháp Báo cáo lớp thành công."
            });
        }

        if (action is "APPROVE_REPORT" or "REQUEST_REVISION")
        {
            var status = action == "APPROVE_REPORT" ? "APPROVED" : "REVISION_REQUESTED";
            var reviewerGuid = GetAuthenticatedUserGuid();

            await ExecuteAsync(@"
                UPDATE ""ClassReports""
                SET 
                    ""Status"" = @status,
                    ""AdminFeedback"" = @fb,
                    ""ReviewedAt"" = NOW(),
                    ""ReviewedBy"" = @revBy,
                    ""UpdatedAt"" = NOW()
                WHERE ""ClassId"" = @clsId AND ""SchoolYear"" = @sy AND ""Period"" = @per AND ""ReportType"" = @rt
            ", ct,
                ("@status", status),
                ("@fb", adminFeedback),
                ("@revBy", reviewerGuid),
                ("@clsId", clsGuid),
                ("@sy", schoolYear),
                ("@per", period),
                ("@rt", reportType));

            return Ok(new
            {
                success = true,
                status,
                message = action == "APPROVE_REPORT"
                    ? "Đã phê duyệt báo cáo lớp thành công!"
                    : "Đã gửi phản hồi yêu cầu lớp chỉnh sửa báo cáo."
            });
        }

        return BadRequest(new { error = "Hành động không hợp lệ (SAVE_DRAFT, SUBMIT_REPORT, APPROVE_REPORT, REQUEST_REVISION)." });
    }

    // -------------------------------------------------------------
    // 9. INCIDENT & SAFETY REPORTS (/api/development/incidents)
    // -------------------------------------------------------------
    [HttpGet("api/development/incidents")]
    public async Task<IActionResult> GetIncidents(
        [FromQuery] string? classId,
        [FromQuery] string? childId,
        [FromQuery] int? month,
        [FromQuery] int? year,
        CancellationToken ct)
    {
        var sql = @"
            SELECT 
                i.*,
                s.""TenHocSinh"",
                s.""NgaySinh"",
                s.""GioiTinh"",
                l.""TenLop""
            FROM ""IncidentReports"" i
            JOIN ""HocSinh"" s ON i.""ChildId"" = s.""Id""
            LEFT JOIN ""Lop"" l ON i.""ClassId"" = l.""Id""
            WHERE 1=1
        ";
        var pars = new List<(string, object?)>();

        if (!string.IsNullOrWhiteSpace(classId) && Guid.TryParse(classId, out var cGuid))
        {
            sql += " AND i.\"ClassId\" = @clsId";
            pars.Add(("@clsId", cGuid));
        }

        if (!string.IsNullOrWhiteSpace(childId) && Guid.TryParse(childId, out var chGuid))
        {
            sql += " AND i.\"ChildId\" = @childId";
            pars.Add(("@childId", chGuid));
        }

        if (month.HasValue && month.Value > 0)
        {
            sql += " AND EXTRACT(MONTH FROM i.\"IncidentDate\") = @month";
            pars.Add(("@month", month.Value));
        }

        if (year.HasValue && year.Value > 0)
        {
            sql += " AND EXTRACT(YEAR FROM i.\"IncidentDate\") = @year";
            pars.Add(("@year", year.Value));
        }

        sql += " ORDER BY i.\"IncidentDate\" DESC";

        var rows = await QueryRowsAsync(sql, ct, pars.ToArray());
        return Ok(rows);
    }

    [HttpPost("api/development/incidents")]
    public async Task<IActionResult> PostIncident([FromBody] JsonElement body, CancellationToken ct)
    {
        string GetStr(string prop) =>
            body.TryGetProperty(prop, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : string.Empty;

        var childIdStr = GetStr("childId");
        var classIdStr = GetStr("classId");
        var incidentType = GetStr("incidentType");
        var severity = string.IsNullOrWhiteSpace(GetStr("severity")) ? "NHE" : GetStr("severity");
        var location = GetStr("location");
        var description = GetStr("description");
        var initialTreatment = GetStr("initialTreatment");
        var handledBy = GetStr("handledBy");
        var parentNotified = !body.TryGetProperty("parentNotified", out var pn) || pn.ValueKind != JsonValueKind.False;
        var parentFeedback = GetStr("parentFeedback");
        var resolutionStatus = string.IsNullOrWhiteSpace(GetStr("resolutionStatus")) ? "DA_XU_LY" : GetStr("resolutionStatus");
        var createdBy = GetStr("createdBy");

        if (!Guid.TryParse(childIdStr, out var chGuid))
            return BadRequest(new { error = "childId không hợp lệ" });

        Guid? clsGuid = Guid.TryParse(classIdStr, out var cGuid) ? cGuid : null;

        var insSql = @"
            INSERT INTO ""IncidentReports"" (
                ""ChildId"", ""ClassId"", ""IncidentDate"", ""IncidentType"", ""Severity"",
                ""Location"", ""Description"", ""InitialTreatment"", ""HandledBy"",
                ""ParentNotified"", ""ParentFeedback"", ""ResolutionStatus"", ""CreatedBy""
            ) VALUES (
                @chId, @clsId, NOW(), @type, @sev,
                @loc, @desc, @treat, @hand,
                @pNotif, @pFeed, @resStat, @crBy
            ) RETURNING ""Id"";
        ";

        var idRows = await QueryRowsAsync(insSql, ct,
            ("@chId", chGuid),
            ("@clsId", (object?)clsGuid ?? DBNull.Value),
            ("@type", incidentType),
            ("@sev", severity),
            ("@loc", location),
            ("@desc", description),
            ("@treat", initialTreatment),
            ("@hand", handledBy),
            ("@pNotif", parentNotified),
            ("@pFeed", parentFeedback),
            ("@resStat", resolutionStatus),
            ("@crBy", createdBy));

        var newId = idRows.FirstOrDefault()?["Id"];
        return Ok(new { success = true, id = newId, message = "Đã lưu biên bản sự cố thành công!" });
    }
}
