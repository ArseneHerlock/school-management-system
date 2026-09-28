using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace NewsService.Infrastructure.Messaging
{
    public class NewsEvent
    {
        public Guid NewsId { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string PhamVi { get; set; } = string.Empty; // GIAOVIEN, PHUHUYNH, HOCSINH
        public DateTime NgayDang { get; set; }
        public string Action { get; set; } = string.Empty; // CREATED, UPDATED, DELETED
    }

    public interface IRabbitMQPublisher
    {
        void PublishNewsEvent(NewsEvent newsEvent);
    }

    public class RabbitMQPublisher : IRabbitMQPublisher, IDisposable
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly ILogger<RabbitMQPublisher> _logger;
        private const string ExchangeName = "news.events";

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

        public void PublishNewsEvent(NewsEvent newsEvent)
        {
            if (_channel == null || !_channel.IsOpen)
            {
                _logger.LogWarning("RabbitMQ channel not available. Skipping publish.");
                return;
            }

            var json = JsonSerializer.Serialize(newsEvent);
            var body = Encoding.UTF8.GetBytes(json);
            var props = _channel.CreateBasicProperties();
            props.ContentType = "application/json";
            props.DeliveryMode = 2;

            _channel.BasicPublish(ExchangeName, routingKey: string.Empty, props, body);
            _logger.LogInformation("Published news event: {Action} for NewsId: {Id}", newsEvent.Action, newsEvent.NewsId);
        }

        public void Dispose()
        {
            _channel?.Close();
            _connection?.Close();
        }
    }
}
