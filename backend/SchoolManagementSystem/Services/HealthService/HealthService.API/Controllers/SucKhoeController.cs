using HealthService.Application.Commands;
using HealthService.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthService.API.Controllers
{
    [ApiController]
[Authorize]
    [Route("api/[controller]")]
    public class SucKhoeController : ControllerBase
    {
        private readonly IMediator _mediator;
        public SucKhoeController(IMediator mediator) => _mediator = mediator;

        // ─────────────────────────────────────────────────────────────────────
        // CREATE
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// [C] Nhập hoặc cập nhật chỉ số sức khỏe cho 1 học sinh (upsert theo ngày đo).
        /// Nếu đã có bản ghi cùng (HocSinhId + NgayDo) thì cập nhật, chưa có thì tạo mới.
        /// Yêu cầu quyền ADMIN.
        /// </summary>
        [Authorize(Roles = "ADMIN,GIAO_VIEN")]
        [HttpPost]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> NhapChiSo([FromBody] NhapChiSoCommand command)
        {
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        /// <summary>
        /// [C] Nhập chỉ số hàng loạt cho cả lớp trong 1 request
        /// (tương ứng nút "Lưu chỉ số cả lớp" trên UI giáo viên).
        /// Yêu cầu quyền ADMIN.
        /// </summary>
        [Authorize(Roles = "ADMIN,GIAO_VIEN")]
        [HttpPost("hang-loat")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> NhapHangLoat([FromBody] NhapHangLoatCommand command)
        {
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────────────
        // READ
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// [R] Lấy 1 bản ghi chỉ số sức khỏe theo Id.
        /// Trả về 404 nếu không tìm thấy.
        /// </summary>
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _mediator.Send(new GetChiSoByIdQuery { Id = id });
            if (result == null) return NotFound(new { Message = $"Không tìm thấy bản ghi với Id = {id}" });
            return Ok(result);
        }

        /// <summary>
        /// [R] Lấy lịch sử chỉ số sức khỏe của 1 học sinh, sắp xếp từ mới nhất đến cũ nhất.
        /// Query param: ?nam=2026 để lọc theo năm học.
        /// </summary>
        [HttpGet("lich-su/{hocSinhId:guid}")]
        public async Task<IActionResult> LichSu(Guid hocSinhId, [FromQuery] int? nam)
        {
            var result = await _mediator.Send(new GetChiSoByHocSinhQuery
            {
                HocSinhId = hocSinhId,
                NamHoc    = nam
            });
            return Ok(result);
        }

        /// <summary>
        /// [R] Lấy chỉ số sức khỏe của nhiều học sinh trong cùng 1 ngày
        /// (tương ứng tab "Theo dõi" trên UI giáo viên).
        /// </summary>
        [Authorize(Roles = "ADMIN,GIAO_VIEN")]
        [HttpPost("ca-lop")]
        public async Task<IActionResult> CaLop([FromBody] GetChiSoTheoCaLopQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        /// <summary>
        /// [R] Tính BMI và phân loại theo chuẩn WHO cho cả lớp trong 1 ngày.
        /// Chỉ tính được cho bé đã có đủ cân nặng + chiều cao.
        ///
        /// Bảng phân loại (WHO):
        ///   BMI &lt; 18.5            → Cân nặng thấp (gầy)
        ///   18.5 – 24.9           → Bình thường
        ///   25.0 – 29.9           → Tiền béo phì (Thừa cân)
        ///   30.0 – 34.9           → Béo phì độ I
        ///   35.0 – 39.9           → Béo phì độ II
        ///   ≥ 40                  → Béo phì độ III
        /// </summary>
        [Authorize(Roles = "ADMIN,GIAO_VIEN")]
        [HttpPost("bmi")]
        public async Task<IActionResult> PhanLoaiBmi([FromBody] GetBmiCaLopQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────────────
        // UPDATE
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// [U] Cập nhật chỉ số sức khỏe của 1 bản ghi theo Id.
        /// Chỉ ghi đè những field được truyền vào (null = giữ nguyên giá trị cũ).
        /// Trả về 404 nếu không tìm thấy Id.
        /// Yêu cầu quyền ADMIN.
        /// </summary>
        [HttpPut("{id:guid}")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> CapNhat(Guid id, [FromBody] CapNhatChiSoCommand command)
        {
            command.Id = id;
            var result = await _mediator.Send(command);
            if (result == null) return NotFound(new { Message = $"Không tìm thấy bản ghi với Id = {id}" });
            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────────────
        // DELETE
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// [D] Xóa 1 bản ghi chỉ số sức khỏe theo Id.
        /// Trả về 404 nếu không tìm thấy Id.
        /// Yêu cầu quyền ADMIN.
        /// </summary>
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Xoa(Guid id)
        {
            var success = await _mediator.Send(new XoaChiSoCommand { Id = id });
            if (!success) return NotFound(new { Message = $"Không tìm thấy bản ghi với Id = {id}" });
            return NoContent(); // 204
        }
    }
}
