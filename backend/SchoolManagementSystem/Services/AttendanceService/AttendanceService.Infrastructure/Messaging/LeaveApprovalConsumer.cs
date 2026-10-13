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

    public LeaveApprovalConsumer(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<LeaveApprovalConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = _configuration["RabbitMQ:Host"]
                        ?? _configuration["RabbitMQ:HostName"]
                        ?? "localhost",
                    Port = int.TryParse(_configuration["RabbitMQ:Port"], out var port) ? port : 5672,
                    UserName = _configuration["RabbitMQ:Username"]
                        ?? _configuration["RabbitMQ:UserName"]
                        ?? "guest",
                    Password = _configuration["RabbitMQ:Password"] ?? "guest",
                    VirtualHost = _configuration["RabbitMQ:VirtualHost"] ?? "/",
                    DispatchConsumersAsync = true,
                    AutomaticRecoveryEnabled = true,
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
                };

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.ExchangeDeclare("school.events", ExchangeType.Topic, durable: true);
                _channel.QueueDeclare("attendance.leave-approved", durable: true, exclusive: false, autoDelete: false);
                _channel.QueueBind("attendance.leave-approved", "school.events", "leave.approved");
                _channel.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);

                var consumer = new AsyncEventingBasicConsumer(_channel);
                consumer.Received += async (_, eventArgs) =>
                {
                    try
                    {
                        await HandleApprovedLeaveAsync(eventArgs.Body.ToArray(), stoppingToken);
                        _channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Could not process approved child leave event. Nacking without requeue.");
                        _channel.BasicNack(eventArgs.DeliveryTag, multiple: false, requeue: false);
                    }
                };

                _channel.BasicConsume("attendance.leave-approved", autoAck: false, consumer: consumer);
                _logger.LogInformation("AttendanceService is listening for approved child leave requests on 'attendance.leave-approved'.");

                var tcs = new TaskCompletionSource<bool>();
                using (stoppingToken.Register(() => tcs.TrySetResult(true)))
                {
                    _connection.ConnectionShutdown += (_, _) => tcs.TrySetResult(false);
                    await tcs.Task;
                }

                if (stoppingToken.IsCancellationRequested) break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Leave approval consumer connection lost or failed. Retrying in 10 seconds...");
                try { _channel?.Dispose(); } catch { }
                try { _connection?.Dispose(); } catch { }
                _channel = null;
                _connection = null;

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    private async Task HandleApprovedLeaveAsync(byte[] body, CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        var payload = root.TryGetProperty("payload", out var p) ? p : root;

        if (TryGetPropertyCaseInsensitive(payload, "subjectType", out var subjectTypeElement))
        {
            var isChild = true;
            if (subjectTypeElement.ValueKind == JsonValueKind.String)
            {
                var val = subjectTypeElement.GetString();
                isChild = string.Equals(val, "Child", StringComparison.OrdinalIgnoreCase);
            }
            else if (subjectTypeElement.ValueKind == JsonValueKind.Number)
            {
                isChild = subjectTypeElement.GetInt32() == 0;
            }

            if (!isChild)
            {
                _logger.LogInformation("Skipping leave.approved event because subjectType is not Child.");
                return;
            }
        }

        var childIdText = GetString(payload, "childId");
        var fromText = GetString(payload, "fromDate");
        var toText = GetString(payload, "toDate");

        if (!Guid.TryParse(childIdText, out var childId) ||
            !DateOnly.TryParse(fromText, out var from) ||
            !DateOnly.TryParse(toText, out var to))
        {
            throw new InvalidOperationException($"Approved leave event has an invalid childId ({childIdText}) or date range ({fromText} to {toText}).");
        }

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();

        for (var day = from; day <= to; day = day.AddDays(1))
        {
            var date = DateTime.SpecifyKind(day.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            var record = await db.DiemDanhs.FirstOrDefaultAsync(x => x.HocSinhId == childId && x.Ngay == date, cancellationToken);
            if (record is null)
            {
                db.DiemDanhs.Add(new DiemDanh
                {
                    Id = Guid.NewGuid(),
                    HocSinhId = childId,
                    Ngay = date,
                    TrangThai = "Vắng có phép"
                });
            }
            else if (record.GioDen is null)
            {
                record.TrangThai = "Vắng có phép";
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Successfully updated excused absence for child {ChildId} from {From} to {To}.", childId, from, to);
    }

    private static bool TryGetPropertyCaseInsensitive(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in element.EnumerateObject())
            {
                if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = prop.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private static string? GetString(JsonElement element, string name)
    {
        if (TryGetPropertyCaseInsensitive(element, name, out var property))
        {
            return property.ValueKind == JsonValueKind.String
                ? property.GetString()
                : property.ToString();
        }
        return null;
    }

    public override void Dispose()
    {
        try { _channel?.Close(); _channel?.Dispose(); } catch { }
        try { _connection?.Close(); _connection?.Dispose(); } catch { }
        _channel = null;
        _connection = null;
        base.Dispose();
    }
}
