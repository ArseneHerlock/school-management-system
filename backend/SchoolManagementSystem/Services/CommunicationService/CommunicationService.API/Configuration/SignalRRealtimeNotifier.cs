using CommunicationService.Application.Interfaces;
using CommunicationService.Application.Messages.DTOs;
using Microsoft.AspNetCore.SignalR;

namespace CommunicationService.API.Hubs
{
    public class SignalRRealtimeNotifier:IMessageRealtimeNotifier
    {
        private readonly IHubContext<ChatHub> _hubContext;
        public SignalRRealtimeNotifier(IHubContext<ChatHub> hubContext)
        {
            _hubContext = hubContext;
        }
        public async Task NotifyNewMessageAsync(

            Guid conversationId,
            Guid receiverUserId,
            MessageResponse message,
            CancellationToken cancellationToken = default

        )
        {

            await _hubContext.Clients.User(receiverUserId.ToString()).SendAsync("ReceiveMessage", conversationId, message, cancellationToken);
        }

    }
}
