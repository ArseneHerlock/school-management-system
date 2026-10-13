using BillingService.Application.Abstractions.Persistence;
using BillingService.Application.DTOs;
using BillingService.Domain.Entities;

namespace BillingService.Application.Services;

public sealed class FeeService(IFeeRepository repository, IUnitOfWork unitOfWork)
{
    public async Task<FeeResponse> CreateAsync(CreateFeeRequest r, CancellationToken ct)
    {
        var entity = new Fee(r.Name, r.ChargeType, r.Amount, r.Unit, r.EffectiveFrom, r.EffectiveTo, r.SchoolYear, r.Description);
        await repository.AddAsync(entity, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<IReadOnlyList<FeeResponse>> GetActiveAsync(string? year, CancellationToken ct) =>
        (await repository.GetActiveAsync(year, ct)).Select(Map).ToList();

    public async Task<FeeResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var fee = await repository.GetAsync(id, ct)
            ?? throw new KeyNotFoundException($"Fee with ID '{id}' was not found.");
        return Map(fee);
    }

    public async Task<FeeResponse> UpdateAmountAsync(Guid id, decimal amount, CancellationToken ct)
    {
        var fee = await repository.GetAsync(id, ct)
            ?? throw new KeyNotFoundException($"Fee with ID '{id}' was not found.");
        fee.UpdateAmount(amount);
        await unitOfWork.SaveChangesAsync(ct);
        return Map(fee);
    }

    public async Task<FeeResponse> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var fee = await repository.GetAsync(id, ct)
            ?? throw new KeyNotFoundException($"Fee with ID '{id}' was not found.");
        fee.Deactivate();
        await unitOfWork.SaveChangesAsync(ct);
        return Map(fee);
    }

    private static FeeResponse Map(Fee x) => new(x.Id, x.Name, x.Description, x.ChargeType, x.Amount, x.Unit, x.SchoolYear, x.IsActive);
}
