using LearningService.Domain.Enums;

namespace LearningService.Domain.Entities;

public sealed class GoodChildFlower
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GoodChildRecordId { get; set; }
    public GoodChildRecord? GoodChildRecord { get; set; }
    public DateOnly FlowerDate { get; set; }
    public FlowerType FlowerType { get; set; } = FlowerType.Daily;
    public string? Reason { get; set; }
    public Guid AwardedBy { get; set; }
    public bool IsRevoked { get; set; }
    public string? RevocationReason { get; set; }
    public Guid? RevokedBy { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAtUtc { get; set; }
    // For a bonus flower, this identifies the four daily flowers consumed by the award.
    public Guid? RedemptionKey { get; set; }
}
