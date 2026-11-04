using ClassService.Application.Commands;
using ClassService.Application.DTOs;
using ClassService.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;

namespace ClassService.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    [Route("api/classes")]
    [Route("api/lops")]
    public class LopController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IRabbitMqEventPublisher _eventPublisher;

        public LopController(IMediator mediator, IRabbitMqEventPublisher eventPublisher)
        {
            _mediator = mediator;
            _eventPublisher = eventPublisher;
        }

        // GET /api/lop
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            [FromQuery] string? search,
            [FromQuery] Guid? khoiId)
        {
            if (page.HasValue || pageSize.HasValue || !string.IsNullOrWhiteSpace(search) || khoiId.HasValue)
            {
                var paged = await _mediator.Send(new GetPagedLopsQuery
                {
                    Page = page ?? 1,
                    PageSize = pageSize ?? 20,
                    Search = search,
                    KhoiId = khoiId
                });
                return Ok(paged);
            }

            var result = await _mediator.Send(new GetAllLopsQuery());
            return Ok(result);
        }

        // GET /api/lop/{id}
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _mediator.Send(new GetLopByIdQuery { Id = id });
            return result == null ? NotFound() : Ok(result);
        }

        // GET /api/lop/{id}/hoc-sinh
        [HttpGet("{id:guid}/hoc-sinh")]
        public async Task<IActionResult> GetHocSinh(Guid id)
        {
            var result = await _mediator.Send(new GetHocSinhByLopQuery { LopId = id });
            return Ok(result);
        }

        // GET /api/lop/hoc-sinh/{hocSinhId}
        [HttpGet("hoc-sinh/{hocSinhId:guid}")]
        public async Task<IActionResult> GetLopByHocSinh(Guid hocSinhId)
        {
            var result = await _mediator.Send(new GetLopsByHocSinhQuery { HocSinhId = hocSinhId });
            return Ok(result);
        }

        // POST /api/lop  (ADMIN only)
        [HttpPost]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Create([FromBody] CreateLopDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.TenLop))
            {
                return BadRequest(new { Message = "Tên lớp không được để trống." });
            }

            var cmd = new CreateLopCommand
            {
                TenLop = dto.TenLop,
                SiSo = dto.SiSo,
                NamHoc = dto.NamHoc,
                GiaoVienChuNhiemId = dto.GiaoVienChuNhiemId,
                GiaoVienPhuId = dto.GiaoVienPhuId,
                KhoiId = dto.KhoiId
            };
            var result = await _mediator.Send(cmd);

            await _eventPublisher.PublishAsync("class.created", new
            {
                id = result.Id,
                tenLop = result.TenLop,
                siSo = result.SiSo,
                namHoc = result.NamHoc,
                giaoVienChuNhiemId = result.GiaoVienChuNhiemId,
                giaoVienPhuId = result.GiaoVienPhuId,
                khoiId = result.KhoiId
            });

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        // PUT /api/lop/{id}  (ADMIN only)
        [HttpPut("{id:guid}")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateLopDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.TenLop))
            {
                return BadRequest(new { Message = "Tên lớp không được để trống." });
            }

            var cmd = new UpdateLopCommand
            {
                Id = id,
                TenLop = dto.TenLop,
                SiSo = dto.SiSo,
                NamHoc = dto.NamHoc,
                GiaoVienChuNhiemId = dto.GiaoVienChuNhiemId,
                GiaoVienPhuId = dto.GiaoVienPhuId,
                KhoiId = dto.KhoiId
            };
            var success = await _mediator.Send(cmd);
            if (!success) return NotFound();

            await _eventPublisher.PublishAsync("class.updated", new
            {
                id = id,
                tenLop = dto.TenLop,
                siSo = dto.SiSo,
                namHoc = dto.NamHoc,
                giaoVienChuNhiemId = dto.GiaoVienChuNhiemId,
                giaoVienPhuId = dto.GiaoVienPhuId,
                khoiId = dto.KhoiId
            });

            return NoContent();
        }

        // DELETE /api/lop/{id}  (ADMIN only)
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var success = await _mediator.Send(new DeleteLopCommand { Id = id });
            if (!success) return NotFound();

            await _eventPublisher.PublishAsync("class.deleted", new { id = id });

            return NoContent();
        }

        // POST /api/lop/{id}/hoc-sinh  (ADMIN only)
        [HttpPost("{id:guid}/hoc-sinh")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> AddHocSinh(Guid id, [FromBody] AddHocSinhLopDto dto)
        {
            var success = await _mediator.Send(new AddHocSinhToLopCommand { LopId = id, HocSinhId = dto.HocSinhId });
            if (!success) return NotFound("Không tìm thấy lớp.");

            await _eventPublisher.PublishAsync("class.student-added", new
            {
                lopId = id,
                hocSinhId = dto.HocSinhId
            });

            return Ok(new { Message = "Đã thêm học sinh vào lớp thành công." });
        }

        // DELETE /api/lop/{id}/hoc-sinh/{hocSinhId}  (ADMIN only)
        [HttpDelete("{id:guid}/hoc-sinh/{hocSinhId:guid}")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> RemoveHocSinh(Guid id, Guid hocSinhId)
        {
            var success = await _mediator.Send(new RemoveHocSinhFromLopCommand { LopId = id, HocSinhId = hocSinhId });
            if (!success) return NotFound("Không tìm thấy học sinh trong lớp.");

            await _eventPublisher.PublishAsync("class.student-removed", new
            {
                lopId = id,
                hocSinhId = hocSinhId
            });

            return NoContent();
        }
    }
}
