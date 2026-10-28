using BillingService.Application.Abstractions.Persistence;
using BillingService.Application.DTOs;
using BillingService.Domain.Entities;

namespace BillingService.Application.Services;

public sealed class FeeService(IFeeRepository repository, IUnitOfWork unitOfWork)
{
    public async Task<FeeResponse> CreateAsync(CreateFeeRequest r, CancellationToken ct)
    {
        var effectiveFrom = r.EffectiveFrom ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var unit = string.IsNullOrWhiteSpace(r.Unit) ? "tháng" : r.Unit;
        var schoolYear = string.IsNullOrWhiteSpace(r.SchoolYear) ? $"{DateTime.UtcNow.Year}-{DateTime.UtcNow.Year + 1}" : r.SchoolYear;
        var entity = new Fee(r.Name, r.ChargeType, r.Amount, unit, effectiveFrom, r.EffectiveTo, schoolYear, r.Description);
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

    public async Task<FeeResponse> UpdateAsync(Guid id, UpdateFeeRequest r, CancellationToken ct)
    {
        var fee = await repository.GetAsync(id, ct)
            ?? throw new KeyNotFoundException($"Fee with ID '{id}' was not found.");
        fee.Update(r.Name, r.Amount, r.Unit, r.Description, r.ChargeType, r.SchoolYear);
        await unitOfWork.SaveChangesAsync(ct);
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
