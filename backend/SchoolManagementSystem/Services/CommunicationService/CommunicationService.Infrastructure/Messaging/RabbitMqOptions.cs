using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Infrastructure.Messaging
{
    public class RabbitMqOptions
    {
        public string Host { get; set; } = "localhost";

        public string HostName { get; set; } = "localhost";

        public int Port { get; set; } = 5672;

        public string UserName { get; set; } = "guest";

        public string Password { get; set; } = "guest";

        public string VirtualHost { get; set; } = "/";

        public string ExchangeName { get; set; }
            = "communication.exchange";

        public string MessageSentQueueName { get; set; }
            = "communication.message-sent";

        public string MessageSentRoutingKey { get; set; }
            = "message.sent";
    }
}
