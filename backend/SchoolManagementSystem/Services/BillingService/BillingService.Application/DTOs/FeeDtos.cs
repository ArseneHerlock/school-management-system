using BillingService.Domain.Enums;
namespace BillingService.Application.DTOs;
public sealed record CreateFeeRequest(string Name,string? Description,ChargeType ChargeType,decimal Amount,string Unit,DateOnly EffectiveFrom,DateOnly? EffectiveTo,string SchoolYear);
public sealed record UpdateFeeAmountRequest(decimal Amount);
public sealed record FeeResponse(Guid Id,string Name,string? Description,ChargeType ChargeType,decimal Amount,string Unit,string SchoolYear,bool IsActive);
