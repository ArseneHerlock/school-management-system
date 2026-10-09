using LearningService.API.Configuration;
using LearningService.API.Grpc;
using LearningService.Infrastructure.Configuration;
using LearningService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddGrpc();
builder.Services.AddProjectJwtAuthentication(builder.Configuration);
builder.Services.AddLearningInfrastructure(builder.Configuration);
var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
app.MapGrpcService<StatusGrpcService>(); app.MapGrpcService<LearningQueryGrpcService>();
app.MapGet("/", () => Results.Ok(new { service = "LearningService", status = "running" }));
app.MapGet("/health", async (LearningDbContext db, CancellationToken ct) => { var canConnect = await db.Database.CanConnectAsync(ct); return canConnect ? Results.Ok(new { status = "healthy", service = "LearningService" }) : Results.Problem("Database unavailable", statusCode: 503); });
app.Run();
