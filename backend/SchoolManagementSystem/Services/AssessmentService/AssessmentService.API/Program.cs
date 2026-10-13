using System.Security.Claims;
using System.Text;
using AssessmentService.API.Grpc;
using AssessmentService.Domain.Entities;
using AssessmentService.Infrastructure.Messaging;
using AssessmentService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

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
            NameClaimType = ClaimTypes.NameIdentifier
        };
    });

builder.Services.AddAuthorization();

// Database
builder.Services.AddDbContext<AssessmentDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AssessmentDatabase")));

// Messaging
builder.Services.AddSingleton<RabbitMqPublisher>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(
                "http://localhost:3000",
                "http://localhost:3001",
                "http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Controllers & gRPC
builder.Services.AddControllers();
builder.Services.AddGrpc();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Database migrations and criteria seeding
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var db = services.GetRequiredService<AssessmentDbContext>();

    var applyMigrations = app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true);
    if (applyMigrations)
    {
        try
        {
            await db.Database.MigrateAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to apply database migrations for AssessmentService.");
        }
    }

    try
    {
        if (!await db.Criteria.AnyAsync())
        {
            var categories = new[]
            {
                ("Phát triển nhận thức", new[]
                {
                    "Nhận biết và phân loại",
                    "Ghi nhớ",
                    "Giải quyết vấn đề",
                    "Tập trung",
                    "Khám phá",
                    "Tư duy logic"
                }),
                ("Ngôn ngữ", new[]
                {
                    "Nghe hiểu",
                    "Diễn đạt",
                    "Từ vựng",
                    "Kể chuyện",
                    "Giao tiếp",
                    "Phát âm"
                }),
                ("Vận động", new[]
                {
                    "Vận động thô",
                    "Vận động tinh",
                    "Phối hợp tay mắt",
                    "Thăng bằng",
                    "Sức bền",
                    "Tự phục vụ"
                }),
                ("Tình cảm xã hội", new[]
                {
                    "Tự tin",
                    "Hợp tác",
                    "Chia sẻ",
                    "Kiểm soát cảm xúc",
                    "Tuân thủ quy tắc",
                    "Quan tâm bạn bè"
                }),
                ("Thẩm mỹ", new[]
                {
                    "Âm nhạc",
                    "Tạo hình",
                    "Cảm thụ nghệ thuật",
                    "Sáng tạo",
                    "Nhịp điệu",
                    "Biểu đạt"
                })
            };

            var i = 1;
            foreach (var (categoryName, criteria) in categories)
            {
                foreach (var name in criteria)
                {
                    db.Criteria.Add(new Criterion
                    {
                        Id = $"C{i:00}",
                        Category = categoryName,
                        Name = name,
                        SortOrder = i++
                    });
                }
            }

            await db.SaveChangesAsync();
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to seed default criteria for AssessmentService.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGrpcService<StatusGrpcService>();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "AssessmentService" }));

app.Run();
