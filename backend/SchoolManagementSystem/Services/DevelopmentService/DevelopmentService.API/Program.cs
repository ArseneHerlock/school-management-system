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
builder.Services.AddHttpClient();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddGrpc();
builder.Services.AddHealthChecks();

// Database
var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? "Host=ep-calm-rice-aoa7o3pq-pooler.c-2.ap-southeast-1.aws.neon.tech;Port=5432;Database=kindergartenDB;Username=neondb_owner;Password=npg_KEid0ysrac2l;SslMode=Require;TrustServerCertificate=true";

builder.Services.AddDbContext<DevelopmentDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddScoped<IDevelopmentService, DevelopmentServiceImpl>();
builder.Services.AddSingleton<RabbitMqEventBus>();
builder.Services.AddHostedService<EventConsumer>();

var app = builder.Build();

// Apply EF Core migrations on startup
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<DevelopmentDbContext>();
        await db.Database.MigrateAsync();
        logger.LogInformation("DevelopmentService migrations applied successfully.");
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Could not apply migrations for DevelopmentService on startup. Continuing startup.");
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
