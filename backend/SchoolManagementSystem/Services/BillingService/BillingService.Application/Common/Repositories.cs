using BillingService.Domain.Entities;

namespace BillingService.Application.Abstractions.Persistence;

public interface IFeeRepository
{
    Task<Fee?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Fee>> GetActiveAsync(string? schoolYear, CancellationToken ct);
    Task AddAsync(Fee entity, CancellationToken ct);
}

public interface IBillingRepository
{
    Task<Billing?> GetAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsForPeriodAsync(Guid childId, string period, string year, CancellationToken ct);
    Task<IReadOnlyList<Billing>> GetAllAsync(Guid? childId, Guid? payerId, string? schoolYear, CancellationToken ct);
    Task AddAsync(Billing entity, CancellationToken ct);
}

public interface IInvoiceRepository
{
    Task<Invoice?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Invoice>> GetAllAsync(Guid? childId, Guid? payerId, string? status, CancellationToken ct);
    Task<bool> ExistsByNumberAsync(string number, CancellationToken ct);
    Task AddAsync(Invoice entity, CancellationToken ct);
}

public interface IPaymentRepository
{
    Task<Payment?> GetByIdempotencyKeyAsync(string key, CancellationToken ct);
    Task<Payment?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Payment>> GetAllAsync(Guid? invoiceId, CancellationToken ct);
    Task<decimal> GetSuccessfulAmountAsync(Guid paymentId, CancellationToken ct);
    Task AddAsync(Payment entity, CancellationToken ct);
}

public interface IRefundRepository
{
    Task<Refund?> GetAsync(Guid id, CancellationToken ct);
    Task<decimal> GetCompletedAmountAsync(Guid paymentId, CancellationToken ct);
    Task<IReadOnlyList<Refund>> GetAllAsync(Guid? paymentId, CancellationToken ct);
    Task AddAsync(Refund entity, CancellationToken ct);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct);
}
