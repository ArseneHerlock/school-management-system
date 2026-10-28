using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HealthService.Application.DTOs;
using MediatR;

namespace HealthService.Application.Commands
{
    /// <summary>
    /// Nhập chỉ số hàng loạt cho cả lớp trong cùng một request.
    /// Giáo viên chỉ cần nhập Chiều cao và Cân nặng, Backend tự động tính toán Z-Score và Kết luận WHO.
    /// </summary>
    public class NhapHangLoatCommand : IRequest<List<ChiSoSucKhoeDto>>
    {
        public DateTime NgayDo { get; set; } = DateTime.UtcNow;
        public List<NhapChiSoDto> DanhSach { get; set; } = new();
    }

    public class NhapHangLoatCommandHandler : IRequestHandler<NhapHangLoatCommand, List<ChiSoSucKhoeDto>>
    {
        private readonly IMediator _mediator;
        public NhapHangLoatCommandHandler(IMediator mediator) => _mediator = mediator;

        public async Task<List<ChiSoSucKhoeDto>> Handle(NhapHangLoatCommand request, CancellationToken cancellationToken)
        {
            var results = new List<ChiSoSucKhoeDto>();
            foreach (var item in request.DanhSach)
            {
                var result = await _mediator.Send(new NhapChiSoCommand
                {
                    HocSinhId = item.HocSinhId,
                    NgayDo    = request.NgayDo,
                    CanNang   = item.CanNang,
                    ChieuCao  = item.ChieuCao,
                    VongDau   = item.VongDau,
                    VongNguc  = item.VongNguc,
                    GhiChu    = item.GhiChu,
                    NgaySinh  = item.NgaySinh,
                    GioiTinh  = item.GioiTinh
                }, cancellationToken);

                results.Add(result);
            }
            return results;
        }
    }
}
