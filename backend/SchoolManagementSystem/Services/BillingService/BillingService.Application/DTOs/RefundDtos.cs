namespace BillingService.Application.DTOs;
public sealed record CreateRefundRequest(Guid PaymentId,decimal Amount,string Reason);
public sealed record RefundResponse(Guid Id,Guid PaymentId,decimal Amount,string Status);
