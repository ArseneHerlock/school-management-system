using Microsoft.EntityFrameworkCore;
using ScheduleService.Application.DTOs;
using ScheduleService.Application.Exceptions;
using ScheduleService.Application.Services;
using ScheduleService.Domain.Entities;
using ScheduleService.Domain.Enums;
using ScheduleService.Infrastructure.Data;
using Xunit;

namespace ScheduleService.Tests;

public class ScheduleServiceTests
{
    private ScheduleDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ScheduleDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new ScheduleDbContext(options);
    }

    [Fact]
    public async Task CreateAsync_WhenTeacherCreates_ShouldBePendingApproval()
    {
        // Arrange
        using var context = CreateDbContext("Test_Teacher_Create");
        var service = new ScheduleServiceImpl(context);

        var dto = new CreateScheduleDto
        {
            TieuDe = "Dã ngoại khám phá thiên nhiên",
            LoaiSuKien = LoaiSuKien.HoatDong,
            Ngay = new DateOnly(2026, 10, 15),
            GioBatDau = "08:00",
            LopId = "lop-choid-2",
            TenLop = "Hoa Hướng Dương",
            NguoiTaoId = "gv-001",
            TenNguoiTao = "Cô Nguyễn Thị Lan",
            VaiTroNguoiTao = "GiaoVien"
        };

        // Act
        var result = await service.CreateAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(TrangThaiDuyet.Pending, result.TrangThai);
        Assert.Equal("Chờ duyệt", result.TenTrangThai);
        Assert.Null(result.NgayDuyet);
    }

    [Fact]
    public async Task CreateAsync_WhenAdminCreates_ShouldBeAutomaticallyApproved()
    {
        // Arrange
        using var context = CreateDbContext("Test_Admin_Create");
        var service = new ScheduleServiceImpl(context);

        var dto = new CreateScheduleDto
        {
            TieuDe = "Khai giảng năm học mới",
            LoaiSuKien = LoaiSuKien.HoatDong,
            Ngay = new DateOnly(2026, 9, 5),
            IsToanTruong = true,
            NguoiTaoId = "admin-01",
            TenNguoiTao = "Ban Giám Hiệu",
            VaiTroNguoiTao = "Admin"
        };

        // Act
        var result = await service.CreateAsync(dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(TrangThaiDuyet.Approved, result.TrangThai);
        Assert.Equal("Đã duyệt", result.TenTrangThai);
        Assert.NotNull(result.NgayDuyet);
        Assert.Equal("admin-01", result.NguoiDuyetId);
    }

    [Fact]
    public async Task ApproveAsync_WhenAdminApproves_ShouldSetStatusApproved()
    {
        // Arrange
        using var context = CreateDbContext("Test_Admin_Approve");
        var service = new ScheduleServiceImpl(context);

        var createResult = await service.CreateAsync(new CreateScheduleDto
        {
            TieuDe = "Tiết âm nhạc: Tập hát bài Cháu yêu bà",
            LoaiSuKien = LoaiSuKien.TietHoc,
            Ngay = new DateOnly(2026, 10, 2),
            GioBatDau = "09:00",
            LopId = "lop-1",
            NguoiTaoId = "gv-01",
            TenNguoiTao = "Cô Mai",
            VaiTroNguoiTao = "GiaoVien"
        });

        // Act
        var approved = await service.ApproveAsync(createResult.Id, new ApproveScheduleDto
        {
            NguoiDuyetId = "admin-1",
            TenNguoiDuyet = "Hiệu Trưởng",
            GhiChu = "Đã duyệt giáo án phù hợp"
        });

        // Assert
        Assert.Equal(TrangThaiDuyet.Approved, approved.TrangThai);
        Assert.Equal("admin-1", approved.NguoiDuyetId);
        Assert.Equal("Hiệu Trưởng", approved.TenNguoiDuyet);
        Assert.NotNull(approved.NgayDuyet);
    }

    [Fact]
    public async Task RejectAsync_WhenAdminRejects_ShouldSetStatusRejectedAndReason()
    {
        // Arrange
        using var context = CreateDbContext("Test_Admin_Reject");
        var service = new ScheduleServiceImpl(context);

        var createResult = await service.CreateAsync(new CreateScheduleDto
        {
            TieuDe = "Hoạt động bơi lội tự do",
            LoaiSuKien = LoaiSuKien.HoatDong,
            Ngay = new DateOnly(2026, 10, 20),
            NguoiTaoId = "gv-01",
            TenNguoiTao = "Cô Mai",
            VaiTroNguoiTao = "GiaoVien"
        });

        // Act
        var rejected = await service.RejectAsync(createResult.Id, new RejectScheduleDto
        {
            NguoiDuyetId = "admin-1",
            TenNguoiDuyet = "Hiệu Trưởng",
            LyDoTuChoi = "Thời tiết không đảm bảo an toàn cho học sinh mầm non"
        });

        // Assert
        Assert.Equal(TrangThaiDuyet.Rejected, rejected.TrangThai);
        Assert.Equal("Thời tiết không đảm bảo an toàn cho học sinh mầm non", rejected.LyDoTuChoi);
    }

    [Fact]
    public async Task GetForParentAsync_ShouldOnlyReturnApprovedLessonsAndSchoolEvents()
    {
        // Arrange
        using var context = CreateDbContext("Test_Parent_Visibility");
        var service = new ScheduleServiceImpl(context);

        // 1. Tiết học đã duyệt (Phụ huynh xem được)
        await service.CreateAsync(new CreateScheduleDto
        {
            TieuDe = "Toán tư duy",
            LoaiSuKien = LoaiSuKien.TietHoc,
            Ngay = new DateOnly(2026, 10, 5),
            LopId = "lop-choid-2",
            VaiTroNguoiTao = "Admin" // Tự động Approved
        });

        // 2. Hoạt động trường đã duyệt (Phụ huynh xem được)
        await service.CreateAsync(new CreateScheduleDto
        {
            TieuDe = "Hội thi bé khoẻ bé ngoan",
            LoaiSuKien = LoaiSuKien.HoatDong,
            Ngay = new DateOnly(2026, 10, 6),
            IsToanTruong = true,
            VaiTroNguoiTao = "Admin" // Tự động Approved
        });

        // 3. Nghỉ lễ đã duyệt (Phụ huynh xem được)
        await service.CreateAsync(new CreateScheduleDto
        {
            TieuDe = "Nghỉ lễ Giỗ Tổ Hùng Vương",
            LoaiSuKien = LoaiSuKien.LeNghi,
            Ngay = new DateOnly(2026, 10, 10),
            IsToanTruong = true,
            VaiTroNguoiTao = "Admin" // Tự động Approved
        });

        // 4. Họp nội bộ giáo viên đã duyệt (Phụ huynh KHÔNG ĐƯỢC XEM)
        await service.CreateAsync(new CreateScheduleDto
        {
            TieuDe = "Họp chi bộ nhà trường",
            LoaiSuKien = LoaiSuKien.Hop,
            Ngay = new DateOnly(2026, 10, 7),
            VaiTroNguoiTao = "Admin"
        });

        // 5. Nhắc nhở riêng của giáo viên (Phụ huynh KHÔNG ĐƯỢC XEM)
        await service.CreateAsync(new CreateScheduleDto
        {
            TieuDe = "Soạn sổ theo dõi dinh dưỡng",
            LoaiSuKien = LoaiSuKien.NhacNho,
            Ngay = new DateOnly(2026, 10, 8),
            VaiTroNguoiTao = "Admin"
        });

        // 6. Tiết học của lớp nhưng CHƯA DUYỆT (Phụ huynh KHÔNG ĐƯỢC XEM)
        await service.CreateAsync(new CreateScheduleDto
        {
            TieuDe = "Tiết âm nhạc chờ duyệt",
            LoaiSuKien = LoaiSuKien.TietHoc,
            Ngay = new DateOnly(2026, 10, 9),
            LopId = "lop-choid-2",
            VaiTroNguoiTao = "GiaoVien" // Pending
        });

        // 7. Tiết học lớp KHÁC (Phụ huynh KHÔNG ĐƯỢC XEM)
        await service.CreateAsync(new CreateScheduleDto
        {
            TieuDe = "Học vẽ Lớp Mầm 1",
            LoaiSuKien = LoaiSuKien.TietHoc,
            Ngay = new DateOnly(2026, 10, 5),
            LopId = "lop-mam-1",
            VaiTroNguoiTao = "Admin"
        });

        // Act
        var parentSchedules = await service.GetForParentAsync("lop-choid-2", new ScheduleFilterDto());

        // Assert
        // Chỉ được lấy 3 sự kiện: Toán tư duy (Lớp Chồi 2), Hội thi (Toàn trường), Nghỉ lễ (Toàn trường)
        Assert.Equal(3, parentSchedules.Count);
        Assert.All(parentSchedules, s => Assert.Equal(TrangThaiDuyet.Approved, s.TrangThai));
        Assert.All(parentSchedules, s => 
            Assert.True(s.LoaiSuKien == LoaiSuKien.TietHoc || s.LoaiSuKien == LoaiSuKien.HoatDong || s.LoaiSuKien == LoaiSuKien.LeNghi));
        Assert.DoesNotContain(parentSchedules, s => s.TieuDe == "Họp chi bộ nhà trường");
        Assert.DoesNotContain(parentSchedules, s => s.TieuDe == "Soạn sổ theo dõi dinh dưỡng");
        Assert.DoesNotContain(parentSchedules, s => s.TieuDe == "Tiết âm nhạc chờ duyệt");
        Assert.DoesNotContain(parentSchedules, s => s.TieuDe == "Học vẽ Lớp Mầm 1");
    }

    [Fact]
    public async Task GetForAdminAsync_ShouldReturnAllEventsAndStatuses()
    {
        // Arrange
        using var context = CreateDbContext("Test_Admin_Visibility");
        var service = new ScheduleServiceImpl(context);

        await service.CreateAsync(new CreateScheduleDto { TieuDe = "Sự kiện 1", VaiTroNguoiTao = "Admin" }); // Approved
        await service.CreateAsync(new CreateScheduleDto { TieuDe = "Sự kiện 2", VaiTroNguoiTao = "GiaoVien" }); // Pending
        var rej = await service.CreateAsync(new CreateScheduleDto { TieuDe = "Sự kiện 3", VaiTroNguoiTao = "GiaoVien" });
        await service.RejectAsync(rej.Id, new RejectScheduleDto { NguoiDuyetId = "ad", TenNguoiDuyet = "Ad", LyDoTuChoi = "No" }); // Rejected

        // Act
        var adminSchedules = await service.GetForAdminAsync(new ScheduleFilterDto());

        // Assert
        Assert.Equal(3, adminSchedules.Count);
        Assert.Contains(adminSchedules, s => s.TrangThai == TrangThaiDuyet.Approved);
        Assert.Contains(adminSchedules, s => s.TrangThai == TrangThaiDuyet.Pending);
        Assert.Contains(adminSchedules, s => s.TrangThai == TrangThaiDuyet.Rejected);
    }

    [Fact]
    public async Task FullCrud_CreateUpdateDelete_ShouldWorkCorrectly()
    {
        // Arrange
        using var context = CreateDbContext("Test_Full_Crud");
        var service = new ScheduleServiceImpl(context);

        // 1. Create
        var created = await service.CreateAsync(new CreateScheduleDto
        {
            TieuDe = "Học đếm que tính",
            LoaiSuKien = LoaiSuKien.TietHoc,
            Ngay = new DateOnly(2026, 11, 1),
            GioBatDau = "08:00",
            GioKetThuc = "09:00",
            DiaDiem = "Phòng A1",
            LopId = "lop-1",
            TenLop = "Hoa Mai",
            NguoiTaoId = "gv-007",
            TenNguoiTao = "Cô Thảo",
            VaiTroNguoiTao = "GiaoVien"
        });
        Assert.NotNull(created.Id);

        // 2. Read by ID
        var fetched = await service.GetByIdAsync(created.Id);
        Assert.Equal("Học đếm que tính", fetched.TieuDe);

        // 3. Update
        var updated = await service.UpdateAsync(created.Id, new UpdateScheduleDto
        {
            TieuDe = "Học đếm que tính và hình học phẳng",
            LoaiSuKien = LoaiSuKien.TietHoc,
            Ngay = new DateOnly(2026, 11, 1),
            GioBatDau = "08:15",
            GioKetThuc = "09:15",
            DiaDiem = "Phòng A1",
            LopId = "lop-1",
            TenLop = "Hoa Mai",
            NguoiCapNhatId = "gv-007",
            VaiTroNguoiCapNhat = "GiaoVien"
        });
        Assert.Equal("Học đếm que tính và hình học phẳng", updated.TieuDe);
        Assert.Equal("08:15", updated.GioBatDau);

        // 4. Delete
        var deleted = await service.DeleteAsync(created.Id, "gv-007", "GiaoVien");
        Assert.True(deleted);

        // 5. Verify Not Found
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(created.Id));
    }
}
