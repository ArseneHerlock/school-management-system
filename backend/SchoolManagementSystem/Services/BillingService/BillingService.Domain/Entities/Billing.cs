using BillingService.Domain.Common;
using BillingService.Domain.Enums;
namespace BillingService.Domain.Entities;
public sealed class Billing : Entity
{
    public Guid ChildId { get; private set; }
    public Guid PayerId { get; private set; }
    public string BillingPeriod { get; private set; } = null!;
    public string SchoolYear { get; private set; } = null!;
    public BillingStatus Status { get; private set; }
    private Billing() { }
    public Billing(Guid childId, Guid payerId, string period, string schoolYear) : base(Guid.NewGuid())
    {
        if(childId==Guid.Empty || payerId==Guid.Empty) throw new ArgumentException("Child and payer are required.");
        ChildId=childId; PayerId=payerId; BillingPeriod=period; SchoolYear=schoolYear; Status=BillingStatus.Pending;
    }
    public void MarkInvoiced() { if(Status!=BillingStatus.Pending) throw new InvalidOperationException("Billing is not pending."); Status=BillingStatus.Invoiced; Touch(); }
    public void Cancel() { if(Status==BillingStatus.Invoiced) throw new InvalidOperationException("Invoiced billing cannot be cancelled directly."); Status=BillingStatus.Cancelled; Touch(); }
}
