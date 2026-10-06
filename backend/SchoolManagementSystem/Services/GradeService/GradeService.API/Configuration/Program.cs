using ServiceStatus;
using SchoolManagementSystem.Messaging;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using GradeService.Application.Common;
using GradeService.Domain.Entities;
using GradeService.Infrastructure;
using GradeService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is not configured.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            RoleClaimType = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
        };
    });
builder.Services.AddAuthorization();


builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddGrpc();
builder.Services.AddSingleton<IRabbitMqEventPublisher, RabbitMqEventPublisher>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGrpcService<StatusGrpcService>();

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

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = typeof(Program).Assembly.GetName().Name }));

app.Run();