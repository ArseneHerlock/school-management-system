namespace BillingService.Application.DTOs;
public sealed record CreateBillingRequest(Guid ChildId,Guid PayerId,string BillingPeriod,string SchoolYear);
public sealed record BillingResponse(Guid Id,Guid ChildId,Guid PayerId,string BillingPeriod,string SchoolYear,string Status);
