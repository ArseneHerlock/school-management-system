namespace AttendanceService.Application.Common;

/// <summary>Centralizes Vietnam local time conversion for attendance operations.</summary>
public static class VietnamTime
{
    private static readonly TimeZoneInfo Zone = ResolveZone();

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

    private static TimeZoneInfo ResolveZone()
    {
        var zoneId = OperatingSystem.IsWindows() ? "SE Asia Standard Time" : "Asia/Ho_Chi_Minh";
        return TimeZoneInfo.FindSystemTimeZoneById(zoneId);
    }
}
