using CommunicationService.Application.Messages.GetMessages;
using CommunicationService.Application.Messages.SendMessage;
using CommunicationService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;



namespace CommunicationService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class MessagesController : ControllerBase
    {
        private readonly SendMessageHandler _sendMessageHandler;
        private readonly GetMessagesHandler _getMessagesHandler;
        private readonly IMessageConversationRepository _conversationRepository;

        public MessagesController(
            SendMessageHandler sendMessageHandler,
            GetMessagesHandler getMessagesHandler,
            IMessageConversationRepository conversationRepository)
        {
            _sendMessageHandler = sendMessageHandler;
            _getMessagesHandler = getMessagesHandler;
            _conversationRepository = conversationRepository;
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(
            SendMessageCommand command,
            CancellationToken cancellationToken)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if(userIdClaim is null)
            {
                return Unauthorized();

            }
            if (!Guid.TryParse(userIdClaim.Value, out var senderId)) return Unauthorized();

            var conversation = await _conversationRepository.GetByIdAsync(command.MessageConversationId, cancellationToken);
            if (conversation is null) return NotFound(new { message = "Cuộc trò chuyện không tồn tại." });
            if (conversation.UserAId != senderId && conversation.UserBId != senderId)
                return Forbid();

            var message = await _sendMessageHandler.Handle(
                command,
                senderId,
                cancellationToken);

            return Ok(message);
        }

        [HttpGet("conversation/{messageConversationId:guid}")]
        public async Task<IActionResult> GetMessages(
            Guid messageConversationId,
            CancellationToken cancellationToken)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim is null || !Guid.TryParse(userIdClaim.Value, out var userId))
                return Unauthorized();

            var conversation = await _conversationRepository.GetByIdAsync(messageConversationId, cancellationToken);
            if (conversation is null) return NotFound();
            if (conversation.UserAId != userId && conversation.UserBId != userId) return Forbid();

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
