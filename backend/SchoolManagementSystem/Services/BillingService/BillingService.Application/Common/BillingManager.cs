using BillingService.Application.Abstractions.Persistence;
using BillingService.Application.DTOs;
using BillingService.Domain.Entities;

namespace BillingService.Application.Services;

public sealed class BillingManager(
    IBillingRepository repository,
    IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<BillingResponse>> GetAllAsync(Guid? childId, Guid? payerId, string? schoolYear, CancellationToken cancellationToken)
        => (await repository.GetAllAsync(childId, payerId, schoolYear, cancellationToken))
            .Select(x => new BillingResponse(x.Id, x.ChildId, x.PayerId, x.BillingPeriod, x.SchoolYear, x.Status.ToString()))
            .ToList();

    public async Task<BillingResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await repository.GetAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Billing with ID '{id}' was not found.");

        return new BillingResponse(
            entity.Id,
            entity.ChildId,
            entity.PayerId,
            entity.BillingPeriod,
            entity.SchoolYear,
            entity.Status.ToString());
    }

    public async Task<BillingResponse> CreateAsync(
        CreateBillingRequest request,
        CancellationToken cancellationToken)
    {
        if (await repository.ExistsForPeriodAsync(
                request.ChildId,
                request.BillingPeriod,
                request.SchoolYear,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Billing already exists for this child and period.");
        }

        var entity = new Billing(
            request.ChildId,
            request.PayerId,
            request.BillingPeriod,
            request.SchoolYear);

        await repository.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new BillingResponse(
            entity.Id,
            entity.ChildId,
            entity.PayerId,
            entity.BillingPeriod,
            entity.SchoolYear,
            entity.Status.ToString());
    }

    public async Task<BillingResponse> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await repository.GetAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"Billing with ID '{id}' was not found.");

        entity.Cancel();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new BillingResponse(
            entity.Id,
            entity.ChildId,
            entity.PayerId,
            entity.BillingPeriod,
            entity.SchoolYear,
            entity.Status.ToString());
    }
}