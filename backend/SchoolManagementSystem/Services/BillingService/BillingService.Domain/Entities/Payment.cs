using BillingService.Domain.Common;
using BillingService.Domain.Enums;
namespace BillingService.Domain.Entities;
public sealed class Payment : Entity
{
    public Guid InvoiceId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentMethod Method { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string IdempotencyKey { get; private set; } = null!;
    public string? ExternalTransactionId { get; private set; }
    public DateTimeOffset? PaidAt { get; private set; }
    private Payment() { }
    public Payment(Guid invoiceId, decimal amount, PaymentMethod method, string idempotencyKey) : base(Guid.NewGuid())
    {
        if(invoiceId==Guid.Empty || amount<=0 || string.IsNullOrWhiteSpace(idempotencyKey)) throw new ArgumentException("Invalid payment.");
        InvoiceId=invoiceId; Amount=amount; Method=method; IdempotencyKey=idempotencyKey; Status=PaymentStatus.Pending;
    }
    public void MarkProcessing(){ if(Status!=PaymentStatus.Pending) throw new InvalidOperationException(); Status=PaymentStatus.Processing; Touch(); }
    public void MarkSucceeded(string? externalTransactionId){ if(Status is PaymentStatus.Succeeded or PaymentStatus.Cancelled) throw new InvalidOperationException(); Status=PaymentStatus.Succeeded; ExternalTransactionId=externalTransactionId; PaidAt=DateTimeOffset.UtcNow; Touch(); }
    public void MarkFailed(){ if(Status==PaymentStatus.Succeeded) throw new InvalidOperationException(); Status=PaymentStatus.Failed; Touch(); }
}
