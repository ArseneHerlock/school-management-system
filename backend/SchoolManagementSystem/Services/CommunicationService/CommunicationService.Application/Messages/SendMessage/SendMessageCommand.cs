using CommunicationService.Domain.Enum;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Messages.SendMessage
{
    public class SendMessageCommand
    {
        public Guid MessageConversationId { get; set; }

        public Guid SenderUserId { get; set; }

        public string MessageContent { get; set; } = string.Empty;

        public MessageType MessageType { get; set; }
    }
}
