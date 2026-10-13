using BillingService.Application.Abstractions.Persistence;
using BillingService.Application.DTOs;
using BillingService.Domain.Entities;
using BillingService.Domain.Enums;

namespace BillingService.Application.Services;

public sealed class RefundService(
    IPaymentRepository payments,
    IRefundRepository refunds,
    IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<RefundResponse>> GetAllAsync(Guid? paymentId, CancellationToken ct)
        => (await refunds.GetAllAsync(paymentId, ct)).Select(x => new RefundResponse(x.Id, x.PaymentId, x.Amount, x.Status.ToString())).ToList();

    public async Task<RefundResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var refund = await refunds.GetAsync(id, ct)
            ?? throw new KeyNotFoundException($"Refund with ID '{id}' was not found.");
        return new RefundResponse(refund.Id, refund.PaymentId, refund.Amount, refund.Status.ToString());
    }

    public async Task<RefundResponse> CreateAsync(
        CreateRefundRequest request,
        CancellationToken cancellationToken)
    {
        var payment = await payments.GetAsync(request.PaymentId, cancellationToken)
            ?? throw new KeyNotFoundException("Payment not found.");

        if (payment.Status != PaymentStatus.Succeeded)
        {
            throw new InvalidOperationException(
                "Only succeeded payments can be refunded.");
        }

        var alreadyRefunded = await refunds.GetCompletedAmountAsync(
            payment.Id,
            cancellationToken);

        if (alreadyRefunded + request.Amount > payment.Amount)
        {
            throw new InvalidOperationException(
                "Refund exceeds refundable amount.");
        }

        var refund = new Refund(
            payment.Id,
            request.Amount,
            request.Reason);

        refund.Complete();

        await refunds.AddAsync(refund, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new(
            refund.Id,
            refund.PaymentId,
            refund.Amount,
            refund.Status.ToString());
    }
}
