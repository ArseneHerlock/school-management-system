using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LeaveService.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task EnsureTablesAsync(DbContext db, ILogger logger)
    {
        try
        {
            var script = db.Database.GenerateCreateScript();
            script = Regex.Replace(script, @"CREATE TABLE (?!IF NOT EXISTS)", "CREATE TABLE IF NOT EXISTS ", RegexOptions.IgnoreCase);
            script = Regex.Replace(script, @"CREATE (UNIQUE )?INDEX (?!IF NOT EXISTS)", "CREATE $1INDEX IF NOT EXISTS ", RegexOptions.IgnoreCase);
            script = Regex.Replace(script, @"CREATE SEQUENCE (?!IF NOT EXISTS)", "CREATE SEQUENCE IF NOT EXISTS ", RegexOptions.IgnoreCase);
            script = Regex.Replace(script, @"CREATE SCHEMA (?!IF NOT EXISTS)", "CREATE SCHEMA IF NOT EXISTS ", RegexOptions.IgnoreCase);
            await db.Database.ExecuteSqlRawAsync(script);
            logger.LogInformation("Database tables ensured successfully for LeaveService.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to ensure database tables for LeaveService.");
        }
    }
}
