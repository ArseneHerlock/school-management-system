using System.Text;
using System.Text.RegularExpressions;
using DevelopmentService.API.Grpc;
using DevelopmentService.Application.Abstractions;
using DevelopmentService.Infrastructure.Messaging;
using DevelopmentService.Infrastructure.Persistence;
using DevelopmentService.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// JWT Bearer Authentication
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

// CORS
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

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddGrpc();
builder.Services.AddHealthChecks();

// Database
var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? "Host=ep-silent-grass-ax8p3v6b-pooler.c-4.us-east-2.aws.neon.tech;Port=5432;Database=kindergartenDB;Username=neondb_owner;Password=npg_TJUcOZ7nyg9z;SslMode=Require;TrustServerCertificate=true";

builder.Services.AddDbContext<DevelopmentDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddScoped<IDevelopmentService, DevelopmentServiceImpl>();
builder.Services.AddSingleton<RabbitMqEventBus>();
builder.Services.AddHostedService<EventConsumer>();

var app = builder.Build();

// Idempotent table initialization for shared database
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<DevelopmentDbContext>();
        var script = db.Database.GenerateCreateScript();
        script = Regex.Replace(script, @"CREATE TABLE (?!IF NOT EXISTS)", "CREATE TABLE IF NOT EXISTS ", RegexOptions.IgnoreCase);
        script = Regex.Replace(script, @"CREATE (UNIQUE )?INDEX (?!IF NOT EXISTS)", "CREATE $1INDEX IF NOT EXISTS ", RegexOptions.IgnoreCase);
        await db.Database.ExecuteSqlRawAsync(script);
        logger.LogInformation("DevelopmentService tables verified/created successfully.");
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Could not run automatic table script for DevelopmentService. Continuing startup.");
    }
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.MapGrpcService<DevelopmentCatalogGrpc>();
app.MapGrpcService<StatusGrpcService>();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "DevelopmentService", timestampUtc = DateTimeOffset.UtcNow }));
app.MapGet("/", () => Results.Ok(new { service = "DevelopmentService", status = "running" }));

app.Run();
