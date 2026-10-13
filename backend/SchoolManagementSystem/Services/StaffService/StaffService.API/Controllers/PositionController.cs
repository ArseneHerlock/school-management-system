using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;
using StaffService.Application.DTOs.Position;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace StaffService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PositionController : ControllerBase
    {
        private readonly IPositionRepository _positionRepository;
        private readonly IRabbitMqEventPublisher _publisher;

        public PositionController(
            IPositionRepository positionRepository,
            IRabbitMqEventPublisher publisher)
        {
            _positionRepository = positionRepository;
            _publisher = publisher;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Position>>> GetAll(CancellationToken ct = default)
        {
            var positions = await _positionRepository.GetAllAsync(ct);

            return Ok(positions);
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<Position>> GetById(Guid id, CancellationToken ct = default)
        {
            var position = await _positionRepository.GetByIdAsync(id, ct);

            if (position == null)
                return NotFound();

            return Ok(position);
        }

        [Authorize(Roles = "ADMIN")]
        [HttpPost]
        public async Task<ActionResult<Position>> Create(
            CreatePositionRequest request,
            CancellationToken ct = default)
        {
            if (await _positionRepository.ExistsByCodeAsync(request.PositionCode, ct))
            {
                return Conflict("PositionCode already exists.");
            }

            var position = new Position
            {
                PositionId = Guid.NewGuid(),
                PositionCode = request.PositionCode,
                PositionName = request.PositionName,
                Description = request.Description,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            await _positionRepository.AddAsync(position, ct);

            await _publisher.PublishAsync("position.created", new
            {
                positionId = position.PositionId,
                positionCode = position.PositionCode,
                positionName = position.PositionName,
                isActive = position.IsActive
            }, ct);

            return CreatedAtAction(
                nameof(GetById),
                new { id = position.PositionId },
                position);
        }

        [Authorize(Roles = "ADMIN")]
        [HttpPut("{id:guid}")]
        public async Task<ActionResult> Update(
            Guid id,
            UpdatePositionRequest request,
            CancellationToken ct = default)
        {
            var position = await _positionRepository.GetByIdAsync(id, ct);

            if (position == null)
                return NotFound();

            if (position.PositionCode != request.PositionCode &&
                await _positionRepository.ExistsByCodeAsync(request.PositionCode, ct))
            {
                return Conflict("PositionCode already exists.");
            }

            position.PositionCode = request.PositionCode;
            position.PositionName = request.PositionName;
            position.Description = request.Description;
            position.UpdatedAt = DateTimeOffset.UtcNow;

            await _positionRepository.UpdateAsync(position, ct);

            await _publisher.PublishAsync("position.updated", new
            {
                positionId = position.PositionId,
                positionCode = position.PositionCode,
                positionName = position.PositionName,
                isActive = position.IsActive
            }, ct);

            return NoContent();
        }

        [Authorize(Roles = "ADMIN")]
        [HttpDelete("{id:guid}")]
        public async Task<ActionResult> Delete(Guid id, CancellationToken ct = default)
        {
            var position = await _positionRepository.GetByIdAsync(id, ct);

            if (position == null)
                return NotFound();

            await _positionRepository.DeleteAsync(position, ct);

            await _publisher.PublishAsync("position.deleted", new
            {
                positionId = id,
                positionCode = position.PositionCode
            }, ct);

            return NoContent();
        }
    }
}
