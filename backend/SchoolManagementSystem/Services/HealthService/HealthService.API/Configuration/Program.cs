using ServiceStatus;
using SchoolManagementSystem.Messaging;
using System.Security.Claims;
using System.Text;
using HealthService.Application.Commands;
using HealthService.Application.Interfaces;
using HealthService.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// DbContext
builder.Services.AddDbContext<HealthDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IHealthDbContext>(p => p.GetRequiredService<HealthDbContext>());

// MediatR
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(NhapChiSoCommand).Assembly));

// CORS "Frontend" policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:3001", "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"]!;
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
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddGrpc();
builder.Services.AddSingleton<IRabbitMqEventPublisher, RabbitMqEventPublisher>();

var app = builder.Build();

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
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "HealthService" }));

// Guarded database migration at startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var config = services.GetRequiredService<IConfiguration>();
    var applyMigrations = config.GetValue<bool?>("Database:ApplyMigrationsOnStartup") ?? true;
    if (applyMigrations)
    {
        try
        {
            var db = services.GetRequiredService<HealthDbContext>();
            await db.Database.MigrateAsync();

            // Tự động đảm bảo các cột chuẩn WHO tồn tại an toàn trong PostgreSQL
            await db.Database.ExecuteSqlRawAsync(@"
                ALTER TABLE ""ChiSoSucKhoe"" ADD COLUMN IF NOT EXISTS ""ThangTuoi"" integer NULL;
                ALTER TABLE ""ChiSoSucKhoe"" ADD COLUMN IF NOT EXISTS ""Haz"" numeric(5,2) NULL;
                ALTER TABLE ""ChiSoSucKhoe"" ADD COLUMN IF NOT EXISTS ""Waz"" numeric(5,2) NULL;
                ALTER TABLE ""ChiSoSucKhoe"" ADD COLUMN IF NOT EXISTS ""Whz"" numeric(5,2) NULL;
                ALTER TABLE ""ChiSoSucKhoe"" ADD COLUMN IF NOT EXISTS ""KetLuanHaz"" text NULL;
                ALTER TABLE ""ChiSoSucKhoe"" ADD COLUMN IF NOT EXISTS ""KetLuanWaz"" text NULL;
                ALTER TABLE ""ChiSoSucKhoe"" ADD COLUMN IF NOT EXISTS ""KetLuanWhz"" text NULL;
                ALTER TABLE ""ChiSoSucKhoe"" ADD COLUMN IF NOT EXISTS ""KetLuanTongThe"" text NULL;
                ALTER TABLE ""ChiSoSucKhoe"" ADD COLUMN IF NOT EXISTS ""TrangThaiTheTrang"" text NULL;
            ");

            logger.LogInformation("Database migration & WHO columns applied successfully for HealthService.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to apply database migration for HealthService.");
        }
    }
}

app.Run();
