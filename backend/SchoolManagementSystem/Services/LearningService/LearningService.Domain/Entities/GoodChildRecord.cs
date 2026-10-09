namespace LearningService.Domain.Entities;

public sealed class GoodChildRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ChildId { get; set; }
    public Guid TeacherId { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }
    public string? TeacherComment { get; set; }
    public string? ParentFeedback { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<GoodChildFlower> Flowers { get; set; } = new List<GoodChildFlower>();
}
