using GradeService.Application.Common;
using GradeService.Domain.Entities;
using GradeService.Infrastructure;
using GradeService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

// Ensure Table and Seed Default Grades if empty
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<GradeDbContext>();
    try
    {
        var sql = @"
            CREATE TABLE IF NOT EXISTS ""Khoi"" (
                ""Id"" uuid NOT NULL PRIMARY KEY,
                ""MaKhoi"" character varying(50) NOT NULL,
                ""TenKhoi"" character varying(100) NOT NULL,
                ""DoTuoiBatDau"" integer NOT NULL,
                ""DoTuoiKetThuc"" integer NOT NULL,
                ""MoTa"" character varying(500),
                ""CreatedAt"" timestamp with time zone NOT NULL,
                ""UpdatedAt"" timestamp with time zone
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Khoi_MaKhoi"" ON ""Khoi"" (""MaKhoi"");
        ";
        await context.Database.ExecuteSqlRawAsync(sql);

        // Seed basic grades if empty
        if (!await context.Khois.AnyAsync())
        {
            var seedGrades = new List<Khoi>
            {
                new()
                {
                    Id = GuidHelper.ToGuid("KHOI_NHA_TRE"),
                    MaKhoi = "KHOI_NHA_TRE",
                    TenKhoi = "Khối Nhà Trẻ",
                    DoTuoiBatDau = 1,
                    DoTuoiKetThuc = 2,
                    MoTa = "Dành cho các bé từ 1 đến 2 tuổi (12 - 36 tháng)",
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Id = GuidHelper.ToGuid("KHOI_MAM"),
                    MaKhoi = "KHOI_MAM",
                    TenKhoi = "Khối Mầm",
                    DoTuoiBatDau = 3,
                    DoTuoiKetThuc = 4,
                    MoTa = "Dành cho các bé từ 3 đến 4 tuổi",
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Id = GuidHelper.ToGuid("KHOI_CHOI"),
                    MaKhoi = "KHOI_CHOI",
                    TenKhoi = "Khối Chồi",
                    DoTuoiBatDau = 4,
                    DoTuoiKetThuc = 5,
                    MoTa = "Dành cho các bé từ 4 đến 5 tuổi",
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Id = GuidHelper.ToGuid("KHOI_LA"),
                    MaKhoi = "KHOI_LA",
                    TenKhoi = "Khối Lá",
                    DoTuoiBatDau = 5,
                    DoTuoiKetThuc = 6,
                    MoTa = "Dành cho các bé từ 5 đến 6 tuổi (chuẩn bị vào lớp 1)",
                    CreatedAt = DateTime.UtcNow
                }
            };
            context.Khois.AddRange(seedGrades);
            await context.SaveChangesAsync();
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[GradeService] Auto-migration error: {ex.Message}");
    }
}

app.Run();