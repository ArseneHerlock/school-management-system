using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Conversations.CreateConversation
{
    public class CreateConversationCommand
    {
        public Guid UserAId { get; set; }
        public Guid UserBId { get; set; }

    }
}
