namespace SchoolManagementSystem.BuildingBlocks.Common;

public sealed record ServiceHealthResponse(
    string Service,
    string Status,
    DateTimeOffset TimestampUtc);
