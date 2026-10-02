using BillingService.Application.Abstractions.Persistence;
using BillingService.Application.DTOs;
using BillingService.Domain.Entities;
namespace BillingService.Application.Services;
public sealed class FeeService(IFeeRepository repository,IUnitOfWork unitOfWork)
{
    public async Task<FeeResponse> CreateAsync(CreateFeeRequest r,CancellationToken ct)
    {
        var entity=new Fee(r.Name,r.ChargeType,r.Amount,r.Unit,r.EffectiveFrom,r.EffectiveTo,r.SchoolYear,r.Description);
        await repository.AddAsync(entity,ct);await unitOfWork.SaveChangesAsync(ct);
        return Map(entity);
    }
    public async Task<IReadOnlyList<FeeResponse>> GetActiveAsync(string year,CancellationToken ct)=>
        (await repository.GetActiveAsync(year,ct)).Select(Map).ToList();
    private static FeeResponse Map(Fee x)=>new(x.Id,x.Name,x.Description,x.ChargeType,x.Amount,x.Unit,x.SchoolYear,x.IsActive);
}
