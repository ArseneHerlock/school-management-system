using CommunicationService.Domain.Enum;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Domain.Entities
{
    public class MessageConversation
    {
        public Guid MessageConversationId { get; set; }
        public Guid UserAId { get; set; }
        public Guid UserBId { get; set; }

        public DateTimeOffset ConversationCreatedAt { get; set; }
        public DateTimeOffset? LastMessageSentAt { get; set; }



        public ICollection<Message> Messages { get; set; } = new List<Message>();






    }
}
