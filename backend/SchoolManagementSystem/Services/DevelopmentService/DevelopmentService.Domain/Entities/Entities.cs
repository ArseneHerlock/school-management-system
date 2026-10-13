namespace DevelopmentService.Domain.Entities;
public sealed class DevelopmentDomain
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<DevelopmentCriterion> Criteria { get; set; } = new List<DevelopmentCriterion>();
}
public sealed class DevelopmentCriterion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DevelopmentDomainId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DevelopmentDomain Domain { get; set; } = null!;
}
public sealed class ChildDevelopmentAssessment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ChildId { get; set; }
    public Guid DevelopmentCriterionId { get; set; }
    public bool Result { get; set; }
    public string AssessmentMethod { get; set; } = "Observation";
    public Guid? ActivityId { get; set; }
    public string? Evidence { get; set; }
    public string? Comment { get; set; }
    public Guid AssessedBy { get; set; }
    public DateTime AssessedAt { get; set; } = DateTime.UtcNow;
}
