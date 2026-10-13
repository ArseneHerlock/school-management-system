using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ParentService.API.GrpcServices;
using ParentService.Application;
using ParentService.Infrastructure;
using ParentService.Infrastructure.Data;
using SchoolManagementSystem.Messaging;
using ServiceStatus;

var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["Jwt:Key"] ?? "SchoolManagementSystem-Jwt-Key-2026-Strong!";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "SchoolManagementSystem.AuthService",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "SchoolManagementSystem",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            RoleClaimType = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
        };
    });

builder.Services.AddAuthorization();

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

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddGrpc();
builder.Services.AddOpenApi();

// Register Clean Architecture layers
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

builder.Services.AddSingleton<IRabbitMqEventPublisher, RabbitMqEventPublisher>();

var app = builder.Build();

// Idempotent table initialization for shared database
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<ParentDbContext>();
        var script = db.Database.GenerateCreateScript();
        script = Regex.Replace(script, @"CREATE TABLE (?!IF NOT EXISTS)", "CREATE TABLE IF NOT EXISTS ", RegexOptions.IgnoreCase);
        script = Regex.Replace(script, @"CREATE (UNIQUE )?INDEX (?!IF NOT EXISTS)", "CREATE $1INDEX IF NOT EXISTS ", RegexOptions.IgnoreCase);
        await db.Database.ExecuteSqlRawAsync(script);
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"PhuHuynh\" ADD COLUMN IF NOT EXISTS \"CCCD\" text;");
        logger.LogInformation("ParentService tables initialized successfully.");
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Could not run automatic table script for ParentService. Continuing startup.");
    }
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.MapGrpcService<StatusGrpcService>();
app.MapGrpcService<ParentGrpcService>();
app.MapGet("/", () => "ParentService API & gRPC Service is running.");
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "ParentService", timestampUtc = DateTimeOffset.UtcNow }));

app.Run();
