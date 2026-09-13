using CommunicationService.Domain.Enum;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Domain.Entities
{
    public class Message
    {
        public Guid MessageId { get; set; }
        public Guid MessageConversationId { get; set; }
        public Guid SenderUserId { get; set; }
        public Guid ReceiverUserId { get; set; }
        public string MessageContent { get; set; } = string.Empty;
        public MessageType MessageType { get; set; }
        public DateTimeOffset MessageSentAt { get; set; }
        public DateTimeOffset? MessageEditAt { get; set; }
        public DateTimeOffset? MessageDelAt { get; set; }
        public MessageConversation messageConversation { get; set; } = null!;
    }
}
