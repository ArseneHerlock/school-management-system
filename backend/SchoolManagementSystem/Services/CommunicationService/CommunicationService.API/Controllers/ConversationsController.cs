using CommunicationService.Application.Conversations.CreateConversation;
using CommunicationService.Application.Conversations.GetConversation;
using CommunicationService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CommunicationService.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class ConversationsController : ControllerBase
{
    private readonly CreateConversationHandler _createConversationHandler;
    private readonly GetConversationHandler _getConversationHandler;
    private readonly IMessageConversationRepository _repository;
    private readonly SchoolManagementSystem.Messaging.IRabbitMqEventPublisher _eventPublisher;

    public ConversationsController(
        CreateConversationHandler createConversationHandler,
        GetConversationHandler getConversationHandler,
        IMessageConversationRepository repository,
        SchoolManagementSystem.Messaging.IRabbitMqEventPublisher eventPublisher)
    {
        _createConversationHandler = createConversationHandler;
        _getConversationHandler = getConversationHandler;
        _repository = repository;
        _eventPublisher = eventPublisher;
    }

    [HttpPost]
    public async Task<IActionResult> CreateConversation(CreateConversationCommand command, CancellationToken cancellationToken)
    {
        var rawUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(rawUserId, out var userId)) return Unauthorized();
        if (command.UserBId == userId) return BadRequest(new { message = "Không thể tạo cuộc trò chuyện với chính mình." });

        command.UserAId = userId;
        var conversation = await _createConversationHandler.Handle(command, cancellationToken);

        await _eventPublisher.PublishAsync("communication.conversation-created", new
        {
            conversationId = conversation.MessageConversationId,
            userAId = conversation.UserAId,
            userBId = conversation.UserBId,
            createdAt = conversation.ConversationCreatedAt
        }, cancellationToken);

        return Ok(conversation);
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        var rawUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(rawUserId, out var userId)) return Unauthorized();

        var conversations = await _repository.GetForUserAsync(userId, cancellationToken);
        return Ok(conversations);
    }

    [HttpGet("{messageConversationId:guid}")]
    public async Task<IActionResult> GetConversation(Guid messageConversationId, CancellationToken cancellationToken)
    {
        var rawUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(rawUserId, out var userId)) return Unauthorized();

        var conversation = await _getConversationHandler.Handle(
            new GetConversationQuery { MessageConversationId = messageConversationId }, cancellationToken);
        if (conversation is null) return NotFound();
        if (conversation.UserAId != userId && conversation.UserBId != userId) return Forbid();
        return Ok(conversation);
    }
}
