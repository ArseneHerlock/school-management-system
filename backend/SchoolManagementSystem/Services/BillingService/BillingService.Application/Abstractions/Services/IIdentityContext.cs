namespace BillingService.Application.Abstractions.Services;
public interface IIdentityContext
{
    Guid? UserId { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
}
