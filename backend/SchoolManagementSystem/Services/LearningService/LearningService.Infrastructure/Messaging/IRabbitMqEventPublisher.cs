namespace LearningService.Infrastructure.Messaging;

public interface IRabbitMqEventPublisher
{
    bool Publish(string eventName, object payload);
}
