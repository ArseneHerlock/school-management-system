using BillingService.Domain.Common;
using BillingService.Domain.Enums;
namespace BillingService.Domain.Entities;
public sealed class Fee : Entity
{
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public ChargeType ChargeType { get; private set; }
    public decimal Amount { get; private set; }
    public string Unit { get; private set; } = "Fixed";
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public string SchoolYear { get; private set; } = null!;
    public bool IsActive { get; private set; }
    private Fee() { }
    public Fee(string name, ChargeType chargeType, decimal amount, string unit, DateOnly from, DateOnly? to, string schoolYear, string? description)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Fee name is required.");
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (string.IsNullOrWhiteSpace(schoolYear)) throw new ArgumentException("School year is required.");
        Name=name; ChargeType=chargeType; Amount=amount; Unit=unit; EffectiveFrom=from; EffectiveTo=to; SchoolYear=schoolYear; Description=description; IsActive=true;
    }
    public void UpdateAmount(decimal amount) { if(amount<0) throw new ArgumentOutOfRangeException(nameof(amount)); Amount=amount; Touch(); }
    public void Update(string? name, decimal amount, string? unit, string? description, ChargeType? chargeType, string? schoolYear)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (!string.IsNullOrWhiteSpace(name)) Name = name;
        if (!string.IsNullOrWhiteSpace(unit)) Unit = unit;
        if (!string.IsNullOrWhiteSpace(schoolYear)) SchoolYear = schoolYear;
        if (chargeType.HasValue) ChargeType = chargeType.Value;
        Description = description;
        Amount = amount;
        Touch();
    }
    public void Deactivate() { IsActive=false; Touch(); }
    public void Activate() { IsActive=true; Touch(); }
}
