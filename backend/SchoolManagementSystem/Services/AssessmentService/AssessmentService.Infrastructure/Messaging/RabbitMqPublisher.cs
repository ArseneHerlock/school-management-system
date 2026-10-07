using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

namespace AssessmentService.Infrastructure.Messaging;

public sealed class RabbitMqPublisher : IDisposable
{
    readonly IConnection? c;
    readonly IModel? ch;

    public RabbitMqPublisher(IConfiguration cfg)
    {
        try
        {
            var f = new ConnectionFactory
            {
                HostName = cfg["RabbitMQ:Host"] ?? "rabbitmq",
                Port = int.TryParse(cfg["RabbitMQ:Port"], out var p) ? p : 5672,
                UserName = cfg["RabbitMQ:Username"] ?? "guest",
                Password = cfg["RabbitMQ:Password"] ?? "guest",
                VirtualHost = cfg["RabbitMQ:VirtualHost"] ?? "/"
            };

            c = f.CreateConnection();
            ch = c.CreateModel();
            ch.ExchangeDeclare("school.events", ExchangeType.Topic, true);
        }
        catch
        {
            c = null;
            ch = null;
        }
    }

    public void Publish(string key, object data)
    {
        if (ch is null || !ch.IsOpen)
            return;

        var body = Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(new
            {
                key,
                data,
                occurredAtUtc = DateTime.UtcNow
            }));

        var p = ch.CreateBasicProperties();
        p.ContentType = "application/json";
        p.DeliveryMode = 2;

        ch.BasicPublish(
            "school.events",
            $"assessment.{key}",
            p,
            body);
    }

    public void Dispose()
    {
        try
        {
            ch?.Close();
            c?.Close();
        }
        catch
        {
        }
    }
}