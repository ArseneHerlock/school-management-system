using ScheduleService.API.GrpcServices;
using ScheduleService.Application;
using ScheduleService.Domain.Entities;
using ScheduleService.Domain.Enums;
using ScheduleService.Infrastructure;
using ScheduleService.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddGrpc();
builder.Services.AddOpenApi();

// Register Clean Architecture layers
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Auto-migrate or ensure database tables are created & seeded
using (var scope = app.Services.CreateScope())
{
    try
    {
        var context = scope.ServiceProvider.GetRequiredService<ScheduleDbContext>();

        // Tao bang neu chua ton tai (lan dau deploy)
        context.Database.EnsureCreated();

        // Tu dong seed du lieu mau neu bang LichTrinh dang trong
        if (!context.LichTrinhs.Any())
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var sampleEvents = new List<LichTrinh>
            {
                new LichTrinh
                {
                    Id = Guid.NewGuid().ToString(),
                    TieuDe = "Thể dục sáng",
                    MoTa = "Sinh hoạt thể dục buổi sáng toàn trường rèn luyện thể lực",
                    LoaiSuKien = LoaiSuKien.HoatDong,
                    Ngay = today.AddDays(1),
                    GioBatDau = "07:00",
                    GioKetThuc = "07:30",
                    DiaDiem = "Sân trường",
                    IsToanTruong = true,
                    NguoiTaoId = "admin-1",
                    TenNguoiTao = "Quản trị viên",
                    VaiTroNguoiTao = "Admin",
                    TrangThai = TrangThaiDuyet.Approved,
                    NguoiDuyetId = "admin-1",
                    TenNguoiDuyet = "Quản trị viên",
                    NgayDuyet = DateTime.UtcNow
                },
                new LichTrinh
                {
                    Id = Guid.NewGuid().ToString(),
                    TieuDe = "Dạy toán – Đếm số",
                    MoTa = "Tiết học toán tư duy: Nhận biết số lượng và đếm đồ vật từ 1 đến 10",
                    LoaiSuKien = LoaiSuKien.TietHoc,
                    Ngay = today.AddDays(2),
                    GioBatDau = "08:30",
                    GioKetThuc = "09:30",
                    DiaDiem = "Phòng B3",
                    LopId = "lop-choid-2",
                    TenLop = "Hoa Hướng Dương",
                    IsToanTruong = false,
                    NguoiTaoId = "gv-lan-1",
                    TenNguoiTao = "Cô Nguyễn Thị Lan",
                    VaiTroNguoiTao = "GiaoVien",
                    TrangThai = TrangThaiDuyet.Approved,
                    NguoiDuyetId = "admin-1",
                    TenNguoiDuyet = "Quản trị viên",
                    NgayDuyet = DateTime.UtcNow
                },
                new LichTrinh
                {
                    Id = Guid.NewGuid().ToString(),
                    TieuDe = "Họp phụ huynh đầu năm",
                    MoTa = "Họp triển khai kế hoạch năm học mới cùng phụ huynh học sinh lớp Hoa Hướng Dương",
                    LoaiSuKien = LoaiSuKien.Hop,
                    Ngay = today.AddDays(3),
                    GioBatDau = "09:00",
                    GioKetThuc = "11:00",
                    DiaDiem = "Hội trường A",
                    LopId = "lop-choid-2",
                    TenLop = "Hoa Hướng Dương",
                    IsToanTruong = false,
                    NguoiTaoId = "gv-lan-1",
                    TenNguoiTao = "Cô Nguyễn Thị Lan",
                    VaiTroNguoiTao = "GiaoVien",
                    TrangThai = TrangThaiDuyet.Approved,
                    NguoiDuyetId = "admin-1",
                    TenNguoiDuyet = "Quản trị viên",
                    NgayDuyet = DateTime.UtcNow
                },
                new LichTrinh
                {
                    Id = Guid.NewGuid().ToString(),
                    TieuDe = "Kiểm tra sức khoẻ định kỳ",
                    MoTa = "Khám mắt, răng hàm mặt và đo chiều cao cân nặng định kỳ đợt 1",
                    LoaiSuKien = LoaiSuKien.KiemTra,
                    Ngay = today.AddDays(5),
                    GioBatDau = "07:30",
                    GioKetThuc = "11:30",
                    DiaDiem = "Phòng Y tế",
                    IsToanTruong = true,
                    NguoiTaoId = "admin-1",
                    TenNguoiTao = "Quản trị viên",
                    VaiTroNguoiTao = "Admin",
                    TrangThai = TrangThaiDuyet.Approved,
                    NguoiDuyetId = "admin-1",
                    TenNguoiDuyet = "Quản trị viên",
                    NgayDuyet = DateTime.UtcNow
                },
                new LichTrinh
                {
                    Id = Guid.NewGuid().ToString(),
                    TieuDe = "Nghỉ lễ Giỗ Tổ Hùng Vương",
                    MoTa = "Toàn thể học sinh và cán bộ giáo viên nghỉ theo quy định nhà nước",
                    LoaiSuKien = LoaiSuKien.LeNghi,
                    Ngay = today.AddDays(10),
                    GioBatDau = "00:00",
                    GioKetThuc = "23:59",
                    IsToanTruong = true,
                    NguoiTaoId = "admin-1",
                    TenNguoiTao = "Quản trị viên",
                    VaiTroNguoiTao = "Admin",
                    TrangThai = TrangThaiDuyet.Approved,
                    NguoiDuyetId = "admin-1",
                    TenNguoiDuyet = "Quản trị viên",
                    NgayDuyet = DateTime.UtcNow
                },
                new LichTrinh
                {
                    Id = Guid.NewGuid().ToString(),
                    TieuDe = "Dã ngoại nông trại xanh",
                    MoTa = "Hoạt động trải nghiệm thực tế cho các bé tìm hiểu thế giới thực vật",
                    LoaiSuKien = LoaiSuKien.HoatDong,
                    Ngay = today.AddDays(7),
                    GioBatDau = "08:00",
                    GioKetThuc = "16:00",
                    DiaDiem = "Nông trại sinh thái Củ Chi",
                    LopId = "lop-choid-2",
                    TenLop = "Hoa Hướng Dương",
                    IsToanTruong = false,
                    NguoiTaoId = "gv-lan-1",
                    TenNguoiTao = "Cô Nguyễn Thị Lan",
                    VaiTroNguoiTao = "GiaoVien",
                    TrangThai = TrangThaiDuyet.Pending // Đang chờ Admin duyệt
                }
            };

            context.LichTrinhs.AddRange(sampleEvents);
            context.SaveChanges();
        }
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Lỗi trong quá trình khởi tạo cơ sở dữ liệu ScheduleService.");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();

app.MapControllers();
app.MapGrpcService<ScheduleGrpcService>();
app.MapGet("/", () => "ScheduleService API & gRPC Service is running.");

app.Run();
