using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace BillingService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<Services.FeeService>();
        services.AddScoped<Services.BillingManager>();
        services.AddScoped<Services.InvoiceService>();
        services.AddScoped<Services.PaymentService>();
        services.AddScoped<Services.RefundService>();

        return services;
    }
}