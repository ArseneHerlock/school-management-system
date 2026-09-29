using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Text;

namespace CommunicationService.Infrastructure.Messaging
{
    public class RabbitMqConnection:IAsyncDisposable
    {
        private readonly RabbitMqOptions _options;
        private IConnection? _connection;

        public RabbitMqConnection(
            IOptions<RabbitMqOptions> options)
        {
            _options = options.Value;
        }

        public async ValueTask DisposeAsync()
        {
            if(_connection is null)
            {
                await _connection.DisposeAsync();
            }
        }
        public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken=default)
        {
            if(_connection is not null && _connection.IsOpen)
            {
                return _connection;
            }
            var factory = new ConnectionFactory
            {
                HostName=_options.HostName,
                Port=_options.Port,
                UserName=_options.UserName,
                Password=_options.Password
            };
            _connection = await factory.CreateConnectionAsync(cancellationToken);
            return _connection;
        }

    }
}
