using ServiceStatus;
using SchoolManagementSystem.Messaging;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using GradeService.Application.Common;
using GradeService.Domain.Entities;
using GradeService.Infrastructure;
using GradeService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// CORS "Frontend" policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:3001", "http://localhost:5173")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// JWT Authentication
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
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddGrpc();
builder.Services.AddSingleton<IRabbitMqEventPublisher, RabbitMqEventPublisher>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGrpcService<StatusGrpcService>();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "GradeService" }));

// Idempotent table creation and default seeding (GradeService has no EF migrations)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var context = services.GetRequiredService<GradeDbContext>();
        var script = context.Database.GenerateCreateScript();
        script = Regex.Replace(script, @"CREATE TABLE (?!IF NOT EXISTS)", "CREATE TABLE IF NOT EXISTS ", RegexOptions.IgnoreCase);
        script = Regex.Replace(script, @"CREATE (UNIQUE )?INDEX (?!IF NOT EXISTS)", "CREATE $1INDEX IF NOT EXISTS ", RegexOptions.IgnoreCase);
        script = Regex.Replace(script, @"CREATE SEQUENCE (?!IF NOT EXISTS)", "CREATE SEQUENCE IF NOT EXISTS ", RegexOptions.IgnoreCase);
        await context.Database.ExecuteSqlRawAsync(script);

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
            logger.LogInformation("Default grades seeded for GradeService.");
        }

        logger.LogInformation("Database tables verified successfully for GradeService.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to initialize database tables for GradeService.");
    }
}

app.Run();