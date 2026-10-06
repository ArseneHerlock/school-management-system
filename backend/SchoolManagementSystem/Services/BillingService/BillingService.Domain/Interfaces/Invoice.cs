using BillingService.Domain.Common;
using BillingService.Domain.Enums;
namespace BillingService.Domain.Entities;
public sealed class Invoice : Entity
{
    private readonly List<InvoiceItem> _items = [];
    public Guid BillingId { get; private set; }
    public Guid ChildId { get; private set; }
    public Guid PayerId { get; private set; }
    public string InvoiceNumber { get; private set; } = null!;
    public DateOnly IssueDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public decimal SubTotal { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public InvoiceStatus Status { get; private set; }
    public IReadOnlyCollection<InvoiceItem> Items => _items.AsReadOnly();
    public decimal OutstandingAmount => TotalAmount - PaidAmount;
    private Invoice() { }
    public Invoice(Guid billingId, Guid childId, Guid payerId, string number, DateOnly issue, DateOnly due) : base(Guid.NewGuid())
    {
        if(due < issue) throw new ArgumentException("Due date cannot precede issue date.");
        BillingId=billingId; ChildId=childId; PayerId=payerId; InvoiceNumber=number; IssueDate=issue; DueDate=due; Status=InvoiceStatus.Unpaid;
    }
    public void AddItem(Guid feeId,string description,decimal quantity,decimal unitPrice)
    {
        if(Status==InvoiceStatus.Cancelled) throw new InvalidOperationException("Cancelled invoice.");
        _items.Add(new InvoiceItem(Id,feeId,description,quantity,unitPrice)); Recalculate(); Touch();
    }
    public void ApplyDiscount(decimal amount)
    {
        if(amount<0 || amount>SubTotal) throw new ArgumentOutOfRangeException(nameof(amount));
        DiscountAmount=amount; Recalculate(); Touch();
    }
    public void RegisterPayment(decimal amount)
    {
        if(Status==InvoiceStatus.Cancelled) throw new InvalidOperationException("Cancelled invoice.");
        if(amount<=0 || PaidAmount+amount>TotalAmount) throw new InvalidOperationException("Payment exceeds outstanding amount.");
        PaidAmount+=amount; Status=PaidAmount==TotalAmount?InvoiceStatus.Paid:InvoiceStatus.PartiallyPaid; Touch();
    }
    public void MarkOverdue(DateOnly date)
    {
        if(Status is InvoiceStatus.Paid or InvoiceStatus.Cancelled) return;
        if(date>DueDate) Status=InvoiceStatus.Overdue;
    }
    public void Cancel()
    {
        if(PaidAmount>0) throw new InvalidOperationException("Invoice with payment cannot be cancelled.");
        Status=InvoiceStatus.Cancelled; Touch();
    }
    private void Recalculate()
    {
        SubTotal=_items.Sum(x=>x.TotalAmount);
        TotalAmount=SubTotal-DiscountAmount;
        if(TotalAmount<PaidAmount) throw new InvalidOperationException("Total cannot be lower than paid amount.");
    }
}
