using BillingService.Domain.Enums;
namespace BillingService.Application.DTOs;
public sealed record CreatePaymentRequest(Guid InvoiceId,decimal Amount,PaymentMethod Method,string IdempotencyKey,string? ExternalTransactionId);
public sealed record PaymentResponse(Guid Id,Guid InvoiceId,decimal Amount,PaymentStatus Status,string? ExternalTransactionId);
