using BillingService.Application.Abstractions.Persistence;
using BillingService.Application.DTOs;
using BillingService.Domain.Entities;

namespace BillingService.Application.Services;

public sealed class InvoiceService(IBillingRepository billings, IInvoiceRepository invoices, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<InvoiceResponse>> GetAllAsync(Guid? childId, Guid? payerId, string? status, CancellationToken ct)
        => (await invoices.GetAllAsync(childId, payerId, status, ct)).Select(Map).ToList();

    public async Task<InvoiceResponse> CreateAsync(CreateInvoiceRequest r, CancellationToken ct)
    {
        var billing = await billings.GetAsync(r.BillingId, ct) ?? throw new KeyNotFoundException("Billing not found.");
        if (billing.ChildId != r.ChildId || billing.PayerId != r.PayerId) throw new InvalidOperationException("Invoice parties do not match billing.");
        if (await invoices.ExistsByNumberAsync(r.InvoiceNumber, ct)) throw new InvalidOperationException("Invoice number already exists.");
        if (r.Items.Count == 0) throw new ArgumentException("Invoice requires at least one item.");
        var invoice = new Invoice(billing.Id, r.ChildId, r.PayerId, r.InvoiceNumber, r.IssueDate, r.DueDate);
        foreach (var item in r.Items) invoice.AddItem(item.FeeId, item.Description, item.Quantity, item.UnitPrice);
        if (r.DiscountAmount > 0) invoice.ApplyDiscount(r.DiscountAmount);
        billing.MarkInvoiced();
        await invoices.AddAsync(invoice, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(invoice);
    }

    public async Task<InvoiceResponse> GetAsync(Guid id, CancellationToken ct) =>
        Map(await invoices.GetAsync(id, ct) ?? throw new KeyNotFoundException($"Invoice with ID '{id}' was not found."));

    public async Task<InvoiceResponse> CancelAsync(Guid id, CancellationToken ct)
    {
        var invoice = await invoices.GetAsync(id, ct) ?? throw new KeyNotFoundException($"Invoice with ID '{id}' was not found.");
        invoice.Cancel();
        await unitOfWork.SaveChangesAsync(ct);
        return Map(invoice);
    }

    public async Task<InvoiceResponse> ApplyDiscountAsync(Guid id, decimal discountAmount, CancellationToken ct)
    {
        var invoice = await invoices.GetAsync(id, ct) ?? throw new KeyNotFoundException($"Invoice with ID '{id}' was not found.");
        invoice.ApplyDiscount(discountAmount);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(invoice);
    }

    private static InvoiceResponse Map(Invoice x) =>
        new(x.Id, x.InvoiceNumber, x.ChildId, x.PayerId, x.SubTotal, x.DiscountAmount, x.TotalAmount, x.PaidAmount, x.OutstandingAmount, x.Status.ToString());
}
