using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AttendanceService.Infrastructure.Messaging
{
    public class AttendanceEvent
    {
        public Guid HocSinhId { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public DateTime Ngay { get; set; }
        public TimeSpan? GioDen { get; set; }
        public TimeSpan? GioVe { get; set; }
    }

    public interface IRabbitMQPublisher
    {
        void PublishAttendanceEvent(AttendanceEvent attendanceEvent);
    }

    public class RabbitMQPublisher : IRabbitMQPublisher, IDisposable
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly ILogger<RabbitMQPublisher> _logger;
        private const string ExchangeName = "attendance.events";

        public RabbitMQPublisher(IConfiguration config, ILogger<RabbitMQPublisher> logger)
        {
            _logger = logger;
            var factory = new ConnectionFactory
            {
                HostName = config["RabbitMQ:Host"] ?? "localhost",
                Port = int.Parse(config["RabbitMQ:Port"] ?? "5672"),
                UserName = config["RabbitMQ:Username"] ?? "guest",
                Password = config["RabbitMQ:Password"] ?? "guest",
                VirtualHost = config["RabbitMQ:VirtualHost"] ?? "/"
            };

            try
            {
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.ExchangeDeclare(ExchangeName, ExchangeType.Fanout, durable: true);
                _logger.LogInformation("RabbitMQ connected successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning("RabbitMQ connection failed: {Message}. Events will not be published.", ex.Message);
                _connection = null!;
                _channel = null!;
            }
        }

        public void PublishAttendanceEvent(AttendanceEvent attendanceEvent)
        {
            if (_channel == null || !_channel.IsOpen)
            {
                _logger.LogWarning("RabbitMQ channel not available. Skipping publish.");
                return;
            }

            var json = JsonSerializer.Serialize(attendanceEvent);
            var body = Encoding.UTF8.GetBytes(json);

            var props = _channel.CreateBasicProperties();
            props.ContentType = "application/json";
            props.DeliveryMode = 2; // persistent

            _channel.BasicPublish(ExchangeName, routingKey: string.Empty, props, body);
            _logger.LogInformation("Published attendance event for HocSinhId: {Id}", attendanceEvent.HocSinhId);
        }

        public void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
        }
    }
}
