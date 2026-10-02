using BillingService.Domain.Common;
using BillingService.Domain.Enums;
namespace BillingService.Domain.Entities;
public sealed class Refund : Entity
{
    public Guid PaymentId { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = null!;
    public RefundStatus Status { get; private set; }
    private Refund() { }
    public Refund(Guid paymentId, decimal amount, string reason) : base(Guid.NewGuid())
    {
        if(paymentId==Guid.Empty || amount<=0 || string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Invalid refund.");
        PaymentId=paymentId; Amount=amount; Reason=reason; Status=RefundStatus.Pending;
    }
    public void Complete(){ if(Status!=RefundStatus.Pending) throw new InvalidOperationException(); Status=RefundStatus.Completed; Touch(); }
    public void Fail(){ if(Status!=RefundStatus.Pending) throw new InvalidOperationException(); Status=RefundStatus.Failed; Touch(); }
}
