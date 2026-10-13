using LearningService.Domain.Enums;

namespace LearningService.Application.DTOs;

public sealed record GoodChildFlowerDto(Guid Id, Guid GoodChildRecordId, DateOnly FlowerDate, FlowerType FlowerType, string? Reason, Guid AwardedBy, bool IsRevoked, string? RevocationReason, Guid? RevokedBy, DateTime CreatedAtUtc, DateTime? RevokedAtUtc);
public sealed record GoodChildRecordDto(Guid Id, Guid ChildId, Guid TeacherId, int Month, int Year, string? TeacherComment, string? ParentFeedback, int DailyFlowerCount, int BonusFlowerCount, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, IReadOnlyList<GoodChildFlowerDto> Flowers);
public sealed record CreateGoodChildRecordRequest(Guid ChildId, int Month, int Year);
public sealed record UpdateGoodChildRecordRequest(string? TeacherComment, string? ParentFeedback);
public sealed record UpdateTeacherCommentRequest(string? Comment);
public sealed record UpdateParentFeedbackRequest(string? Feedback);
public sealed record AwardFlowerRequest(DateOnly FlowerDate, string? Reason);
public sealed record RevokeFlowerRequest(string Reason);
public sealed record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
