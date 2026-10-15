using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using NewsService.API.Hubs;
using NewsService.API.Middleware;
using NewsService.API.Realtime;
using NewsService.Application;
using NewsService.Application.Interfaces;
using NewsService.Infrastructure;
using NewsService.Infrastructure.Messaging;
using NewsService.Infrastructure.Persistence;
using SchoolManagementSystem.BuildingBlocks.Caching;
using ServiceStatus;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddRedisCache(builder.Configuration);

builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = false;
});
builder.Services.AddSingleton<INewsRealtimeNotifier, SignalRNewsRealtimeNotifier>();
builder.Services.AddSingleton<INewsEventPublisher, RabbitMQPublisher>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "NewsService API",
        Version = "v1",
        Description = "Quan ly tin tuc, thong bao truong hoc"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhap JWT token: Bearer {token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException("Jwt:Key chua duoc cau hinh. Hay cap qua Jwt__Key.");

if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("NewsDb")))
    throw new InvalidOperationException("ConnectionStrings:NewsDb chua duoc cau hinh. Hay cap qua ConnectionStrings__NewsDb.");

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
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
            NameClaimType = System.Security.Claims.ClaimTypes.Name,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        // SignalR WebSocket clients send JWT in ?access_token=...
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];

                if (!string.IsNullOrWhiteSpace(accessToken) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/hubs/news"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            },

            OnAuthenticationFailed = context =>
            {
                Console.WriteLine("=== JWT AUTHENTICATION FAILED ===");
                Console.WriteLine(context.Exception.ToString());

                return Task.CompletedTask;
            },

            OnTokenValidated = context =>
            {
                Console.WriteLine("=== JWT TOKEN VALIDATED ===");

                foreach (var claim in context.Principal?.Claims ??
                        Enumerable.Empty<System.Security.Claims.Claim>())
                {
                    Console.WriteLine(
                        $"TYPE={claim.Type} | VALUE={claim.Value}");
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    var origins = new[] { "http://localhost:3000", "http://localhost:3001", "http://localhost:5173" };
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddGrpc();

var app = builder.Build();

if (app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NewsDbContext>();
        await db.Database.MigrateAsync();
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Failed to apply migrations on startup for NewsService.");
    }
}

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "NewsService v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGrpcService<StatusGrpcService>();
app.MapHub<NewsHub>("/hubs/news");

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "NewsService",
    timestampUtc = DateTimeOffset.UtcNow
})).AllowAnonymous();

app.MapGet("/health/ready", async (NewsDbContext db, CancellationToken ct) =>
{
    try
    {
        await db.Database.CanConnectAsync(ct);
        return Results.Ok(new
        {
            status = "ready",
            service = typeof(Program).Assembly.GetName().Name,
            database = "connected",
            timestampUtc = DateTimeOffset.UtcNow
        });
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "NewsService readiness check failed.");
        return Results.Json(new
        {
            status = "not_ready",
            service = typeof(Program).Assembly.GetName().Name,
            database = "unavailable",
            timestampUtc = DateTimeOffset.UtcNow
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

public partial class Program { }
