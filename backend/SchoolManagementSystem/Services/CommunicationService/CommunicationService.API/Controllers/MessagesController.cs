using CommunicationService.Application.Messages.GetMessages;
using CommunicationService.Application.Messages.SendMessage;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CommunicationService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MessagesController : ControllerBase
    {
        private readonly SendMessageHandler _sendMessageHandler;
        private readonly GetMessagesHandler _getMessagesHandler;

        public MessagesController(
            SendMessageHandler sendMessageHandler,
            GetMessagesHandler getMessagesHandler)
        {
            _sendMessageHandler = sendMessageHandler;
            _getMessagesHandler = getMessagesHandler;
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(
            SendMessageCommand command,
            CancellationToken cancellationToken)
        {
            var message = await _sendMessageHandler.Handle(
                command,
                cancellationToken);

            return Ok(message);
        }

        [HttpGet("conversation/{messageConversationId:guid}")]
        public async Task<IActionResult> GetMessages(
            Guid messageConversationId,
            CancellationToken cancellationToken)
        {
            var query = new GetMessagesQuery
            {
                MessageConversationId = messageConversationId
            };

            var messages = await _getMessagesHandler.Handle(
                query,
                cancellationToken);

            return Ok(messages);
        }
    }
}
