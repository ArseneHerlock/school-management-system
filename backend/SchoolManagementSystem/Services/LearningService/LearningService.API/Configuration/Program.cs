using LearningService.API.Configuration;
using LearningService.API.Grpc;
using LearningService.Infrastructure.Configuration;
using LearningService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Controllers & OpenAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// gRPC
builder.Services.AddGrpc();

// JWT Authentication
builder.Services.AddProjectJwtAuthentication(builder.Configuration);

// Infrastructure (DbContext, RabbitMQ, GrpcClients)
builder.Services.AddLearningInfrastructure(builder.Configuration);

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

var app = builder.Build();

// Database migration guarded with try-catch
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var db = services.GetRequiredService<LearningDbContext>();

    var applyMigrations = app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", true);
    if (applyMigrations)
    {
        try
        {
            await db.Database.MigrateAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to apply database migrations for LearningService.");
        }
    }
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
app.MapGrpcService<LearningQueryGrpcService>();

app.MapGet("/", () => Results.Ok(new { service = "LearningService", status = "running" }));
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "LearningService" }));

app.Run();
