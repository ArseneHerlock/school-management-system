namespace AssessmentService.Domain.Entities;

public sealed class Assessment
{
    public Guid Id { get; set; }

    public string ChildId { get; set; } = "";

    public Guid TeacherUserId { get; set; }

    public DateOnly Date { get; set; }

    public string CriterionId { get; set; } = "";

    public int Score { get; set; }

    public string? Note { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class Criterion
{
    public string Id { get; set; } = "";

    public string Category { get; set; } = "";

    public string Name { get; set; } = "";

    public int SortOrder { get; set; }
}

public sealed class Reward
{
    public Guid Id { get; set; }

    public string ChildId { get; set; } = "";

    public Guid TeacherUserId { get; set; }

    public DateOnly Date { get; set; }

    public string RewardType { get; set; } = "";

    public string? Note { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}