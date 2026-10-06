using CommunicationService.Application.Contracts;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Application.Interfaces
{
    public interface IMessageEventPublisher
    {
        Task PublishMessageSentAsync(
            MessageSentEvent messageEvent,
            CancellationToken cancellationToken = default);
    }
}
