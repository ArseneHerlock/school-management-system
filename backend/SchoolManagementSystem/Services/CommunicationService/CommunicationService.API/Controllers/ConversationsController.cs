using CommunicationService.Application.Conversations.CreateConversation;
using CommunicationService.Application.Conversations.GetConversation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CommunicationService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ConversationsController : ControllerBase
    {
        private readonly CreateConversationHandler _createConversationHandler;
        private readonly GetConversationHandler _getConversationHandler;
        public ConversationsController(CreateConversationHandler createConversationHandler,GetConversationHandler getConversationHandler)
        {
            _createConversationHandler = createConversationHandler;
            _getConversationHandler = getConversationHandler;
        }
        [HttpPost]
        public async Task<IActionResult> CreateConversation(CreateConversationCommand command, CancellationToken cancellationToken)
        {
            var conversation = await _createConversationHandler.Handle(command, cancellationToken);
            return Ok(conversation);
        }

        [HttpGet("{messageConversationId:guid}")]
        public async Task<IActionResult> GetConversation(Guid messageConversationId,CancellationToken cancellationToken)
        {
            var query = new GetConversationQuery
            {
                MessageConversationId = messageConversationId
            };
            var conversation = await _getConversationHandler.Handle(query, cancellationToken);
            if (conversation is null)
                return NotFound();
            return Ok(conversation);
        }
    }
}
