namespace BillingService.Domain.Common;
public abstract class Entity
{
    public Guid Id { get; protected set; }
    public DateTimeOffset CreatedAt { get; protected set; }
    public DateTimeOffset UpdatedAt { get; protected set; }
    protected Entity() { }
    protected Entity(Guid id) { Id=id; CreatedAt=UpdatedAt=DateTimeOffset.UtcNow; }
    protected void Touch() => UpdatedAt=DateTimeOffset.UtcNow;
}
