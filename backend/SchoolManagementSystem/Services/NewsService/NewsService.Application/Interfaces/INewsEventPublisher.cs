namespace NewsService.Application.Interfaces;

public interface INewsEventPublisher
{
    void Publish(NewsEvent newsEvent);
    Task<bool> PublishAsync(string routingKey, object payload, CancellationToken ct = default);
}

/// <summary>Integration event payload kept compatible with the existing RabbitMQ contract.</summary>
public sealed record NewsEvent(
    Guid NewsId,
    string TieuDe,
    string PhamVi,
    DateTime NgayDang,
    string Action);
