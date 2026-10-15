using ServiceStatus;
using SchoolManagementSystem.Messaging;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SchoolManagementSystem.AuthService.Infrastructure;
using SchoolManagementSystem.AuthService.Infrastructure.Identity;
using SchoolManagementSystem.AuthService.Infrastructure.Persistence;
using SchoolManagementSystem.BuildingBlocks.Caching;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Register Redis Cache
builder.Services.AddRedisCache(builder.Configuration);

// Connect to Database
var connectionString = builder.Configuration.GetConnectionString("AuthDb")
    ?? throw new InvalidOperationException("ConnectionString 'AuthDb' was not be found.");

builder.Services.AddDbContext<AuthDbContext>(option => option.UseNpgsql(connectionString));
builder.Services.AddDataProtection();

// Set rule for password
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<AuthDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddInfrastructure();

// CORS Frontend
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

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(option =>
    {
        option.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
            NameClaimType = System.Security.Claims.ClaimTypes.Name,

            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    builder.Configuration["Jwt:Key"]
                    ?? throw new InvalidOperationException("Jwt signing key is not configured")
                )
            )
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("MustNotChangePassword", policy =>
    {
        policy.RequireAssertion(context =>
        {
            var mustChangePassword =
                context.User.FindFirst("must_change_password")?.Value;

            return !string.Equals(
                mustChangePassword,
                "true",
                StringComparison.OrdinalIgnoreCase);
        });
    });
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddGrpc();
builder.Services.AddSingleton<IRabbitMqEventPublisher, RabbitMqEventPublisher>();

var app = builder.Build();

// Guarded database migrations
var applyMigrations = builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup", true);
if (applyMigrations)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await dbContext.Database.MigrateAsync();
        app.Logger.LogInformation("Database migration completed for AuthService.");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "An error occurred while migrating the database for AuthService. Startup will continue.");
    }
}

// Guarded seeders
try
{
    using var scope = app.Services.CreateScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    await IdentitySeeder.SeedRolesAsync(roleManager);
    await AdminSeeder.SeederAsync(userManager, roleManager, builder.Configuration);
    app.Logger.LogInformation("Identity seeding completed for AuthService.");
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "An error occurred while seeding Identity data for AuthService. Startup will continue.");
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGrpcService<StatusGrpcService>();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "AuthService" })).AllowAnonymous();

app.Run();