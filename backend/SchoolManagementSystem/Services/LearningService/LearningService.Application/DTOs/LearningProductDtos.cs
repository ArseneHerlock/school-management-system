namespace LearningService.Application.DTOs;

public sealed record LearningProductDto(Guid Id, Guid ChildId, Guid? ActivityId, Guid MediaId, string Title, string? Description, Guid CreatedBy, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc);
public sealed record CreateLearningProductRequest(Guid ChildId, Guid? ActivityId, Guid MediaId, string Title, string? Description);
public sealed record UpdateLearningProductRequest(Guid? ActivityId, Guid MediaId, string Title, string? Description);
