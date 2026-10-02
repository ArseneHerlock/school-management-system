using CommunicationService.Application.Messages.DTOs;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Interfaces
{
    public interface IMessageRealtimeNotifier
    {
        Task NotifyNewMessageAsync(

            Guid conversationId,
            Guid receiverUserId,
            MessageResponse message,
            CancellationToken cancellationToken=default

        );
        
    }
}
