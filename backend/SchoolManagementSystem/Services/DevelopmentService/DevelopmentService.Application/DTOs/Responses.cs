namespace DevelopmentService.Application.DTOs;
public record DomainResponse(Guid Id,string Code,string Name,string? Description,bool IsActive);
public record CriterionResponse(Guid Id,Guid DevelopmentDomainId,string Code,string Name,string? Description,bool IsActive);
public record AssessmentResponse(Guid Id,Guid ChildId,Guid DevelopmentCriterionId,bool Result,string AssessmentMethod,Guid? ActivityId,string? Evidence,string? Comment,Guid AssessedBy,DateTime AssessedAt);
