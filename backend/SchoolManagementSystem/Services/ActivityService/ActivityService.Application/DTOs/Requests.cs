namespace ActivityService.Application.DTOs;
public record CreateActivityRequest(string Code, string Name, string? Description, string? Instructions, int? MinAgeMonths, int? MaxAgeMonths);
public record UpdateActivityRequest(string Code, string Name, string? Description, string? Instructions, int? MinAgeMonths, int? MaxAgeMonths, bool IsActive);
public record LinkCriterionRequest(Guid DevelopmentCriterionId, string? ObservationGuide);
public record ActivityResponse(Guid Id, string Code, string Name, string? Description, string? Instructions, int? MinAgeMonths, int? MaxAgeMonths, bool IsActive, DateTime CreatedAt, IReadOnlyList<ActivityCriterionResponse> DevelopmentCriteria);
public record ActivityCriterionResponse(Guid Id, Guid DevelopmentCriterionId, string? ObservationGuide);
