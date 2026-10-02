namespace BillingService.Domain.Entities;
public sealed class InvoiceItem
{
    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public Guid FeeId { get; private set; }
    public string Description { get; private set; } = null!;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TotalAmount => Quantity * UnitPrice;
    private InvoiceItem() { }
    public InvoiceItem(Guid invoiceId, Guid feeId, string description, decimal quantity, decimal unitPrice)
    {
        if(quantity<=0 || unitPrice<0) throw new ArgumentException("Invalid invoice item.");
        Id=Guid.NewGuid(); InvoiceId=invoiceId; FeeId=feeId; Description=description; Quantity=quantity; UnitPrice=unitPrice;
    }
}
