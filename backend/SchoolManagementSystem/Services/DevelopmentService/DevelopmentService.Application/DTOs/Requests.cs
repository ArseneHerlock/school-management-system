namespace DevelopmentService.Application.DTOs;
public record CreateDomainRequest(string Code, string Name, string? Description);
public record UpdateDomainRequest(string Code, string Name, string? Description, bool IsActive);
public record CreateCriterionRequest(Guid DevelopmentDomainId, string Code, string Name, string? Description);
public record UpdateCriterionRequest(Guid DevelopmentDomainId, string Code, string Name, string? Description, bool IsActive);
public record CreateAssessmentRequest(Guid ChildId, Guid DevelopmentCriterionId, bool Result, string? AssessmentMethod, Guid? ActivityId, string? Evidence, string? Comment, Guid? AssessedBy, DateTime? AssessedAt);
public record UpdateAssessmentRequest(bool Result, string? AssessmentMethod, Guid? ActivityId, string? Evidence, string? Comment, Guid? AssessedBy, DateTime? AssessedAt);
