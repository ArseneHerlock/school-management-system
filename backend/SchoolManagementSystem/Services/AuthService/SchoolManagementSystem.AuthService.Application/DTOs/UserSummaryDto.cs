namespace SchoolManagementSystem.AuthService.Application.DTOs;
public sealed record UserSummaryDto(string Id,string UserName,string? Email,string Status,bool MustChangePassword,IReadOnlyList<string> Roles);
