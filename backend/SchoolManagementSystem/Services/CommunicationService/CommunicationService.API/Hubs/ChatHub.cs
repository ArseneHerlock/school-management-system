using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CommunicationService.API.Hubs
{
    [Authorize]
    public class ChatHub:Hub
    {
        public override async Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrWhiteSpace(userId))
            {
                Context.Abort();
                return;
            }
            await base.OnConnectedAsync();

        }
    }
}
