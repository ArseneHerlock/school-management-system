using ClassService.Application.Commands;
using ClassService.Application.DTOs;
using ClassService.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClassService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LopController : ControllerBase
    {
        private readonly IMediator _mediator;
        public LopController(IMediator mediator) => _mediator = mediator;

        // GET /api/lop
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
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

        // POST /api/lop  (ADMIN only)
        [HttpPost]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Create([FromBody] CreateLopDto dto)
        {
            var cmd = new CreateLopCommand
            {
                TenLop = dto.TenLop,
                SiSo = dto.SiSo,
                NamHoc = dto.NamHoc,
                GiaoVienChuNhiemId = dto.GiaoVienChuNhiemId,
                KhoiId = dto.KhoiId
            };
            var result = await _mediator.Send(cmd);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        // PUT /api/lop/{id}  (ADMIN only)
        [HttpPut("{id:guid}")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateLopDto dto)
        {
            var cmd = new UpdateLopCommand
            {
                Id = id,
                TenLop = dto.TenLop,
                SiSo = dto.SiSo,
                NamHoc = dto.NamHoc,
                GiaoVienChuNhiemId = dto.GiaoVienChuNhiemId,
                KhoiId = dto.KhoiId
            };
            var success = await _mediator.Send(cmd);
            return success ? NoContent() : NotFound();
        }

        // DELETE /api/lop/{id}  (ADMIN only)
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var success = await _mediator.Send(new DeleteLopCommand { Id = id });
            return success ? NoContent() : NotFound();
        }

        // POST /api/lop/{id}/hoc-sinh  (ADMIN only)
        [HttpPost("{id:guid}/hoc-sinh")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> AddHocSinh(Guid id, [FromBody] AddHocSinhLopDto dto)
        {
            var success = await _mediator.Send(new AddHocSinhToLopCommand { LopId = id, HocSinhId = dto.HocSinhId });
            return success ? Ok(new { Message = "Đã thêm học sinh vào lớp thành công." }) : NotFound("Không tìm thấy lớp.");
        }
    }
}
