using CommunicationService.API.Hubs;
using CommunicationService.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace CommunicationService.API.DependencyInjection
{
    
    public static class SignalRServiceRegistration
    {
        public static IServiceCollection AddSignalRService(this IServiceCollection services)
        {
            services.AddSignalR();
            services.AddScoped<IMessageRealtimeNotifier, SignalRRealtimeNotifier>();
            services.AddSingleton<IUserIdProvider, SignalRUserIdProvider>();
            return services;
        }

    }
}
