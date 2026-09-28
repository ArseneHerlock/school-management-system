using AttendanceService.Infrastructure.Data;
using AttendanceService.Application.Interfaces;
using AttendanceService.Application.Commands;
using AttendanceService.Infrastructure.Messaging;
using AttendanceService.API.Hubs;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// DbContext
builder.Services.AddDbContext<AttendanceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IAttendanceDbContext>(provider => provider.GetRequiredService<AttendanceDbContext>());

// MediatR
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CheckInCommand).Assembly));

// RabbitMQ Publisher (Singleton vì giữ connection lâu dài)
builder.Services.AddSingleton<IRabbitMQPublisher, RabbitMQPublisher>();

// SignalR
builder.Services.AddSignalR();

// CORS (cho phép frontend kết nối SignalR)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()); // Cần thiết cho SignalR
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowFrontend");
app.UseAuthorization();
app.MapControllers();

// Map SignalR Hub endpoint
app.MapHub<AttendanceHub>("/hubs/attendance");

app.Run();
