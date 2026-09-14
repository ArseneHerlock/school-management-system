using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Messages.GetMessages
{
    public class GetMessagesQuery
    {
        public Guid MessageConversationId { get; set; }
    }
}
