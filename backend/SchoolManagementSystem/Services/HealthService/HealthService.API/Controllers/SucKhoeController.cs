using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HealthService.Application.Commands;
using HealthService.Application.Common.WhoStandards;
using HealthService.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;

namespace HealthService.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class SucKhoeController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IRabbitMqEventPublisher _eventPublisher;

        public SucKhoeController(IMediator mediator, IRabbitMqEventPublisher eventPublisher)
        {
            _mediator = mediator;
            _eventPublisher = eventPublisher;
        }

        // ─────────────────────────────────────────────────────────────────────
        // READ
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// [R] Lấy danh sách các bản ghi chỉ số sức khỏe với bộ lọc tùy chọn (hocSinhId, ngayDo, thang, nam/namHoc).
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] Guid? hocSinhId,
            [FromQuery] DateTime? ngayDo,
            [FromQuery] int? thang,
            [FromQuery] int? nam,
            [FromQuery] int? namHoc)
        {
            var result = await _mediator.Send(new GetAllChiSoQuery
            {
                HocSinhId = hocSinhId,
                NgayDo = ngayDo,
                Thang = thang,
                NamHoc = nam ?? namHoc
            });
            return Ok(result);
        }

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
        /// Query param: ?nam=2026&ngaySinh=2022-06-15&gioiTinh=Nữ để tính toán chính xác Z-Score WHO.
        /// </summary>
        [HttpGet("lich-su/{hocSinhId:guid}")]
        public async Task<IActionResult> LichSu(
            Guid hocSinhId,
            [FromQuery] int? nam,
            [FromQuery] DateTime? ngaySinh,
            [FromQuery] string? gioiTinh)
        {
            var result = await _mediator.Send(new GetChiSoByHocSinhQuery
            {
                HocSinhId = hocSinhId,
                NamHoc    = nam,
                NgaySinh  = ngaySinh,
                GioiTinh  = gioiTinh
            });
            return Ok(result);
        }

        /// <summary>
        /// [R] Lấy chỉ số sức khỏe của nhiều học sinh trong cùng 1 ngày
        /// (tương ứng tab "Theo dõi" trên UI giáo viên).
        /// </summary>
        [HttpPost("ca-lop")]
        public async Task<IActionResult> CaLop([FromBody] GetChiSoTheoCaLopQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        /// <summary>
        /// [R] Lấy dữ liệu Biểu đồ Tăng trưởng WHO (HAZ, WAZ, WHZ) xuyên suốt quá trình học của trẻ.
        /// Dành cho Phụ huynh xem con mình và Admin xem từng trẻ.
        /// </summary>
        [HttpGet("who/bieu-do/{hocSinhId:guid}")]
        public async Task<IActionResult> GetBieuDoTangTruong(
            Guid hocSinhId,
            [FromQuery] string? tenHocSinh,
            [FromQuery] DateTime? ngaySinh,
            [FromQuery] string? gioiTinh)
        {
            var result = await _mediator.Send(new GetBieuDoTangTruongQuery
            {
                HocSinhId = hocSinhId,
                TenHocSinh = tenHocSinh,
                NgaySinh = ngaySinh,
                GioiTinh = gioiTinh
            });
            return Ok(result);
        }

        /// <summary>
        /// [R] Thống kê tổng quan tình trạng thể trạng lớp/trường theo chuẩn WHO cho Admin và Giáo viên.
        /// </summary>
        [HttpPost("who/thong-ke-lop")]
        public async Task<IActionResult> GetThongKeTheTrangLop([FromBody] GetThongKeTheTrangLopQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        /// <summary>
        /// [R] Lấy đường cong chuẩn tham chiếu WHO (0-60 tháng tuổi và 65-120 cm chiều cao).
        /// </summary>
        [HttpGet("who/chuan-curves")]
        public IActionResult GetWhoStandardCurves([FromQuery] string? gioiTinh = "Nam")
        {
            var isMale = WhoGrowthStandardsService.IsMale(gioiTinh);
            return Ok(new
            {
                GioiTinh = isMale ? "Nam" : "Nữ",
                Haz = WhoGrowthStandardsService.GetHazReferenceCurve(isMale),
                Waz = WhoGrowthStandardsService.GetWazReferenceCurve(isMale),
                Whz = WhoGrowthStandardsService.GetWhzReferenceCurve(isMale)
            });
        }

        /// <summary>
        /// [R] Tính BMI và phân loại theo chuẩn WHO cho cả lớp trong 1 ngày (giữ lại tương thích API cũ).
        /// </summary>
        [HttpPost("bmi")]
        public async Task<IActionResult> PhanLoaiBmi([FromBody] GetBmiCaLopQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────────────
        // CREATE
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// [C] Nhập hoặc cập nhật chỉ số sức khỏe cho 1 học sinh (upsert theo ngày đo).
        /// Tự động tính toán Z-score và kết luận WHO tại Backend.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> NhapChiSo([FromBody] NhapChiSoCommand command)
        {
            if (command.HocSinhId == Guid.Empty)
            {
                return BadRequest(new { Message = "HocSinhId không hợp lệ." });
            }

            var result = await _mediator.Send(command);

            await _eventPublisher.PublishAsync("health.record-created", new
            {
                id = result.Id,
                hocSinhId = result.HocSinhId,
                ngayDo = result.NgayDo,
                canNang = result.CanNang,
                chieuCao = result.ChieuCao,
                vongDau = result.VongDau,
                vongNguc = result.VongNguc,
                haz = result.Haz,
                waz = result.Waz,
                whz = result.Whz,
                trangThaiTheTrang = result.TrangThaiTheTrang
            });

            return Ok(result);
        }

        /// <summary>
        /// [C] Nhập chỉ số hàng loạt cho cả lớp trong 1 request.
        /// Giáo viên chỉ cần nhập Chiều cao & Cân nặng, Backend tính toàn bộ chỉ số còn lại.
        /// </summary>
        [HttpPost("hang-loat")]
        public async Task<IActionResult> NhapHangLoat([FromBody] NhapHangLoatCommand command)
        {
            if (command.DanhSach == null || command.DanhSach.Count == 0)
            {
                return BadRequest(new { Message = "Danh sách học sinh không được rỗng." });
            }

            var result = await _mediator.Send(command);

            foreach (var item in result)
            {
                await _eventPublisher.PublishAsync("health.record-created", new
                {
                    id = item.Id,
                    hocSinhId = item.HocSinhId,
                    ngayDo = item.NgayDo,
                    canNang = item.CanNang,
                    chieuCao = item.ChieuCao,
                    vongDau = item.VongDau,
                    vongNguc = item.VongNguc,
                    haz = item.Haz,
                    waz = item.Waz,
                    whz = item.Whz,
                    trangThaiTheTrang = item.TrangThaiTheTrang
                });
            }

            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────────────
        // UPDATE
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// [U] Cập nhật chỉ số sức khỏe của 1 bản ghi theo Id.
        /// </summary>
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> CapNhat(Guid id, [FromBody] CapNhatChiSoCommand command)
        {
            command.Id = id;
            var result = await _mediator.Send(command);
            if (result == null) return NotFound(new { Message = $"Không tìm thấy bản ghi với Id = {id}" });

            await _eventPublisher.PublishAsync("health.record-updated", new
            {
                id = result.Id,
                hocSinhId = result.HocSinhId,
                ngayDo = result.NgayDo,
                canNang = result.CanNang,
                chieuCao = result.ChieuCao,
                vongDau = result.VongDau,
                vongNguc = result.VongNguc
            });

            return Ok(result);
        }

        // ─────────────────────────────────────────────────────────────────────
        // DELETE
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// [D] Xóa 1 bản ghi chỉ số sức khỏe theo Id.
        /// </summary>
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Xoa(Guid id)
        {
            var success = await _mediator.Send(new XoaChiSoCommand { Id = id });
            if (!success) return NotFound(new { Message = $"Không tìm thấy bản ghi với Id = {id}" });

            await _eventPublisher.PublishAsync("health.record-deleted", new { id = id });

            return NoContent();
        }
    }
}
