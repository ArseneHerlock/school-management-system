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
            object message,
            CancellationToken cancellationToken=default

        );
        
    }
}
