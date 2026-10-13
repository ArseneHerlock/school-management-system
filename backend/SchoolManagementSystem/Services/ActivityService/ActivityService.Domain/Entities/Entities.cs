namespace ActivityService.Domain.Entities;
public sealed class Activity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? Instructions { get; set; }
    public int? MinAgeMonths { get; set; }
    public int? MaxAgeMonths { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<ActivityDevelopmentCriterion> DevelopmentCriteria { get; set; } = new List<ActivityDevelopmentCriterion>();
}
public sealed class ActivityDevelopmentCriterion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ActivityId { get; set; }
    public Guid DevelopmentCriterionId { get; set; }
    public string? ObservationGuide { get; set; }
    public Activity Activity { get; set; } = null!;
}
