using System;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScheduleService.Infrastructure.Persistence;

namespace ScheduleService.API.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class ScheduleQueryController(ScheduleDbContext db) : ControllerBase
{
    private static readonly Regex UuidRegex = new(@"^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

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

    [HttpGet("api/schedules/query")]
    [HttpGet("api/schedule")]
    public async Task<IActionResult> QuerySchedule(
        [FromQuery] string? classId,
        [FromQuery] string? childId,
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromQuery] string? type,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(childId) && string.IsNullOrWhiteSpace(classId) && Guid.TryParse(childId, out var cGuid))
        {
            var childRows = await QueryRowsAsync(@"SELECT ""LopId"" FROM ""HocSinh"" WHERE ""Id"" = @cid", ct, ("@cid", cGuid));
            if (childRows.Count > 0 && childRows[0]["LopId"] != null)
            {
                classId = Convert.ToString(childRows[0]["LopId"]);
            }
        }

        if (!string.IsNullOrWhiteSpace(classId) && !UuidRegex.IsMatch(classId))
        {
            var clsRows = await QueryRowsAsync(@"SELECT ""Id"" FROM ""Lop"" WHERE ""TenLop"" ILIKE @name LIMIT 1", ct, ("@name", $"%{classId}%"));
            if (clsRows.Count > 0 && clsRows[0]["Id"] != null)
            {
                classId = Convert.ToString(clsRows[0]["Id"]);
            }
        }

        var conditions = new List<string>();
        var paramList = new List<(string, object?)>();

        if (!string.IsNullOrWhiteSpace(classId))
        {
            conditions.Add(@"(s.""ClassId""::text = @classId OR s.""IsSchoolWide"" = TRUE)");
            paramList.Add(("@classId", classId));
        }
        else
        {
            conditions.Add(@"(s.""IsSchoolWide"" = TRUE OR s.""ClassId"" IS NOT NULL)");
        }

        if (!string.IsNullOrWhiteSpace(from))
        {
            conditions.Add(@"s.""Date"" >= @from::date");
            paramList.Add(("@from", from));
        }

        if (!string.IsNullOrWhiteSpace(to))
        {
            conditions.Add(@"s.""Date"" <= @to::date");
            paramList.Add(("@to", to));
        }

        if (!string.IsNullOrWhiteSpace(type) && int.TryParse(type, out var typeInt))
        {
            conditions.Add(@"s.""Type"" = @type");
            paramList.Add(("@type", typeInt));
        }

        var whereClause = conditions.Count > 0 ? $"WHERE {string.Join(" AND ", conditions)}" : "";

        var sql = $@"
            SELECT 
                s.""Id"" as id,
                s.""Title"" as title,
                s.""Description"" as description,
                s.""Type"" as type,
                TO_CHAR(s.""Date"", 'YYYY-MM-DD') as date,
                TO_CHAR(s.""StartTime"", 'HH24:MI') as ""startTime"",
                TO_CHAR(s.""EndTime"", 'HH24:MI') as ""endTime"",
                s.""Location"" as location,
                s.""ClassId"" as ""classId"",
                s.""IsSchoolWide"" as ""isSchoolWide"",
                s.""Status"" as status,
                COALESCE(l.""TenLop"", 'Toàn trường') as ""className""
            FROM ""schedule_entries"" s
            LEFT JOIN ""Lop"" l ON s.""ClassId""::text = l.""Id""::text
            {whereClause}
            ORDER BY s.""Date"" ASC, s.""StartTime"" ASC
        ";

        var schedules = await QueryRowsAsync(sql, ct, paramList.ToArray());
        return Ok(schedules);
    }
}
