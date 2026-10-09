using System.Text.Json;
using AttendanceService.Domain.Entities;
using AttendanceService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace AttendanceService.Infrastructure.Messaging;

/// <summary>
/// Converts an approved child leave request into daily excused-absence records.
/// The consumer is idempotent so redelivered events do not create duplicate attendance rows.
/// </summary>
public sealed class LeaveApprovalConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<LeaveApprovalConsumer> _logger;
    private IConnection? _connection;
    private IModel? _channel;

    public LeaveApprovalConsumer(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<LeaveApprovalConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _configuration["RabbitMQ:Host"] ?? "rabbitmq",
                Port = int.TryParse(_configuration["RabbitMQ:Port"], out var port) ? port : 5672,
                UserName = _configuration["RabbitMQ:Username"] ?? "guest",
                Password = _configuration["RabbitMQ:Password"] ?? "guest",
                VirtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/"
            };
            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            _channel.ExchangeDeclare("school.events", ExchangeType.Topic, durable: true);
            _channel.QueueDeclare("attendance.leave-approved", durable: true, exclusive: false, autoDelete: false);
            _channel.QueueBind("attendance.leave-approved", "school.events", "leave.approved");

            var consumer = new EventingBasicConsumer(_channel);
            consumer.Received += (_, eventArgs) =>
            {
                try
                {
                    HandleApprovedLeave(eventArgs.Body.ToArray(), stoppingToken).GetAwaiter().GetResult();
                    _channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Could not process approved child leave event.");
                    _channel.BasicNack(eventArgs.DeliveryTag, multiple: false, requeue: true);
                }
            };
            _channel.BasicConsume("attendance.leave-approved", autoAck: false, consumer);
            _logger.LogInformation("AttendanceService is listening for approved child leave requests.");
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (Exception ex) { _logger.LogError(ex, "Leave approval consumer stopped."); }
    }

    private async Task HandleApprovedLeave(byte[] body, CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        if (!root.TryGetProperty("payload", out var payload)) return;
        var childIdText = GetString(payload, "childId");
        var fromText = GetString(payload, "fromDate");
        var toText = GetString(payload, "toDate");
        if (!Guid.TryParse(childIdText, out var childId) || !DateOnly.TryParse(fromText, out var from) || !DateOnly.TryParse(toText, out var to))
            throw new InvalidOperationException("Approved leave event has an invalid child or date range.");

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            var date = DateTime.SpecifyKind(day.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            var record = await db.DiemDanhs.FirstOrDefaultAsync(x => x.HocSinhId == childId && x.Ngay == date, cancellationToken);
            if (record is null)
            {
                db.DiemDanhs.Add(new DiemDanh { Id = Guid.NewGuid(), HocSinhId = childId, Ngay = date, TrangThai = "Vắng có phép" });
            }
            else if (record.GioDen is null)
            {
                record.TrangThai = "Vắng có phép";
            }
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private static string? GetString(JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                return property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : property.Value.ToString();
        return null;
    }

    public override void Dispose()
    {
        try { _channel?.Close(); _connection?.Close(); } catch { }
        base.Dispose();
    }
}
