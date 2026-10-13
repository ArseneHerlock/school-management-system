namespace LearningService.Infrastructure.Messaging;

public interface IRabbitMqEventPublisher
{
    bool Publish(string eventName, object payload);
    Task<bool> PublishAsync(string eventName, object payload, CancellationToken ct = default);
}
