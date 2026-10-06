using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StaffService.Application.DTOs.Position;
using StaffService.Application.Interfaces;
using StaffService.Domain.Entities;

namespace StaffService.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
[Authorize]
    public class PositionController : ControllerBase
    {
        private readonly IPositionRepository _positionRepository;

        public PositionController(IPositionRepository positionRepository)
        {
            _positionRepository = positionRepository;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Position>>> GetAll()
        {
            var positions = await _positionRepository.GetAllAsync();

            return Ok(positions);
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<Position>> GetById(Guid id)
        {
            var position = await _positionRepository.GetByIdAsync(id);

            if (position == null)
                return NotFound();

            return Ok(position);
        }

        [Authorize(Roles = "ADMIN")]
    [HttpPost]
        public async Task<ActionResult<Position>> Create(
            CreatePositionRequest request)
        {
            if (await _positionRepository.ExistsByCodeAsync(
                    request.PositionCode))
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

            await _positionRepository.AddAsync(position);

            return CreatedAtAction(
                nameof(GetById),
                new { id = position.PositionId },
                position);
        }

        [Authorize(Roles = "ADMIN")]
    [HttpPut("{id:guid}")]
        public async Task<ActionResult> Update(
            Guid id,
            UpdatePositionRequest request)
        {
            var position =
                await _positionRepository.GetByIdAsync(id);

            if (position == null)
                return NotFound();

            if (position.PositionCode != request.PositionCode &&
                await _positionRepository.ExistsByCodeAsync(
                    request.PositionCode))
            {
                return Conflict("PositionCode already exists.");
            }

            position.PositionCode = request.PositionCode;
            position.PositionName = request.PositionName;
            position.Description = request.Description;
            position.UpdatedAt = DateTimeOffset.UtcNow;

            await _positionRepository.UpdateAsync(position);

            return NoContent();
        }

        [Authorize(Roles = "ADMIN")]
    [HttpDelete("{id:guid}")]
        public async Task<ActionResult> Delete(Guid id)
        {
            var position =
                await _positionRepository.GetByIdAsync(id);

            if (position == null)
                return NotFound();

            await _positionRepository.DeleteAsync(position);

            return NoContent();
        }
    }
}
