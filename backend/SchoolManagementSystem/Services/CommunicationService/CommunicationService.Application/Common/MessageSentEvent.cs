using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Contracts
{
    public class MessageSentEvent
    {
        public Guid MessageId { get; set; }
        public Guid MessageConversationId { get; set; }
        public Guid SenderUserId { get; set; }
        public Guid ReceiverUserId { get; set; }
        public string MessageContent { get; set; } = string.Empty;
        public int MessageType { get; set; }
        public DateTimeOffset MessageSentAt { get; set; }
        public DateTimeOffset? MessageEditAt { get; set; }
        public DateTimeOffset? MessageDelAt { get; set; }
    }
}
