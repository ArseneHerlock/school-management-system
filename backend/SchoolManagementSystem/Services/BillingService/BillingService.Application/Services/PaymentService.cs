using BillingService.Application.Abstractions.Persistence;
using BillingService.Application.DTOs;
using BillingService.Domain.Entities;

namespace BillingService.Application.Services;

public sealed class PaymentService(IPaymentRepository payments, IInvoiceRepository invoices, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<PaymentResponse>> GetAllAsync(Guid? invoiceId, CancellationToken ct)
        => (await payments.GetAllAsync(invoiceId, ct)).Select(Map).ToList();

    public async Task<PaymentResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var payment = await payments.GetAsync(id, ct)
            ?? throw new KeyNotFoundException($"Payment with ID '{id}' was not found.");
        return Map(payment);
    }

    public async Task<PaymentResponse> CreateAsync(CreatePaymentRequest r, CancellationToken ct)
    {
        var existing = await payments.GetByIdempotencyKeyAsync(r.IdempotencyKey, ct);
        if (existing is not null) return Map(existing);
        var invoice = await invoices.GetAsync(r.InvoiceId, ct) ?? throw new KeyNotFoundException("Invoice not found.");
        if (r.Amount > invoice.OutstandingAmount) throw new InvalidOperationException("Payment exceeds outstanding balance.");
        var payment = new Payment(invoice.Id, r.Amount, r.Method, r.IdempotencyKey);
        payment.MarkProcessing();
        payment.MarkSucceeded(r.ExternalTransactionId);
        invoice.RegisterPayment(r.Amount);
        await payments.AddAsync(payment, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(payment);
    }

    private static PaymentResponse Map(Payment x) => new(x.Id, x.InvoiceId, x.Amount, x.Status, x.ExternalTransactionId);
}
