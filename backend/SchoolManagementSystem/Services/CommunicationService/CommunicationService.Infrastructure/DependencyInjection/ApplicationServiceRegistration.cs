using CommunicationService.Application.Conversations.CreateConversation;
using CommunicationService.Application.Conversations.GetConversation;
using CommunicationService.Application.Messages.GetMessages;
using CommunicationService.Application.Messages.SendMessage;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Infrastructure.DependencyInjection
{
    public static class ApplicationServiceRegistration
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<CreateConversationHandler>();
            services.AddScoped<GetConversationHandler>();
            services.AddScoped<SendMessageHandler>();
            services.AddScoped<GetMessagesHandler>();
            return services;

        }
    }
}
