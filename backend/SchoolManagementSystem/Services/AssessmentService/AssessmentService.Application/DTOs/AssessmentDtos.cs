namespace AssessmentService.Application.DTOs;

public sealed record CriterionDto(string Id, string Category, string Name, int SortOrder);

public sealed record CreateAssessmentRequest(string ChildId, DateOnly Date, string CriterionId, int Score, string? Note);

public sealed record UpdateAssessmentRequest(DateOnly Date, string CriterionId, int Score, string? Note);

public sealed record AssessmentResponse(Guid Id, string ChildId, Guid TeacherUserId, DateOnly Date, string CriterionId, int Score, string? Note, DateTime CreatedAtUtc);

public sealed record CreateRewardRequest(string ChildId, DateOnly Date, string RewardType, string? Note);

public sealed record UpdateRewardRequest(DateOnly Date, string RewardType, string? Note);

public sealed record RewardResponse(Guid Id, string ChildId, Guid TeacherUserId, DateOnly Date, string RewardType, string? Note, DateTime CreatedAtUtc);
