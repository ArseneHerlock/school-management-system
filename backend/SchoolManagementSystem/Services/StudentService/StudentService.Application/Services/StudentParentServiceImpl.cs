using Microsoft.EntityFrameworkCore;
using StudentService.Application.DTOs;
using StudentService.Application.Exceptions;
using StudentService.Application.Interfaces;
using StudentService.Domain.Entities;

namespace StudentService.Application.Services;

public class StudentParentServiceImpl : IStudentParentService
{
    private readonly IStudentDbContext _context;

    public StudentParentServiceImpl(IStudentDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ParentOfStudentDto>> GetParentsByStudentIdAsync(string studentId, CancellationToken cancellationToken = default)
    {
        var studentExists = await _context.HocSinhs.AnyAsync(s => s.Id == studentId, cancellationToken);
        if (!studentExists)
        {
            throw new NotFoundException(nameof(HocSinh), studentId);
        }

        var relations = await _context.PhuHuynh_HocSinhs
            .AsNoTracking()
            .Include(r => r.PhuHuynh)
            .Where(r => r.HocSinhId == studentId)
            .OrderByDescending(r => r.LaLienHeChinh)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return relations.Select(r => new ParentOfStudentDto
        {
            ParentId = r.PhuHuynhId,
            HoTen = r.PhuHuynh.HoTen,
            SoDienThoai = r.PhuHuynh.SoDienThoai,
            TaiKhoanId = r.PhuHuynh.TaiKhoanId,
            QuanHe = r.QuanHe,
            LaLienHeChinh = r.LaLienHeChinh,
            LinkedAt = r.CreatedAt
        });
    }

    public async Task<IEnumerable<StudentOfParentDto>> GetStudentsByParentIdAsync(string parentId, CancellationToken cancellationToken = default)
    {
        var parentExists = await _context.PhuHuynhs.AnyAsync(p => p.Id == parentId, cancellationToken);
        if (!parentExists)
        {
            throw new NotFoundException(nameof(PhuHuynh), parentId);
        }

        var relations = await _context.PhuHuynh_HocSinhs
            .AsNoTracking()
            .Include(r => r.HocSinh)
            .Where(r => r.PhuHuynhId == parentId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return relations.Select(r => new StudentOfParentDto
        {
            StudentId = r.HocSinhId,
            TenHocSinh = r.HocSinh.TenHocSinh,
            NgaySinh = r.HocSinh.NgaySinh,
            GioiTinh = r.HocSinh.GioiTinh,
            DiaChi = r.HocSinh.DiaChi,
            LopId = r.HocSinh.LopId,
            TrangThaiHoc = r.HocSinh.TrangThaiHoc,
            QuanHe = r.QuanHe,
            LaLienHeChinh = r.LaLienHeChinh,
            LinkedAt = r.CreatedAt
        });
    }

    public async Task<ParentOfStudentDto> AssignParentAsync(string studentId, AssignParentDto dto, CancellationToken cancellationToken = default)
    {
        var student = await _context.HocSinhs.FirstOrDefaultAsync(s => s.Id == studentId, cancellationToken);
        if (student == null)
        {
            throw new NotFoundException(nameof(HocSinh), studentId);
        }

        var parent = await _context.PhuHuynhs.FirstOrDefaultAsync(p => p.Id == dto.ParentId, cancellationToken);
        if (parent == null)
        {
            throw new NotFoundException(nameof(PhuHuynh), dto.ParentId);
        }

        // Nếu đặt làm liên hệ chính, bỏ cờ liên hệ chính của các phụ huynh khác thuộc học sinh này
        if (dto.LaLienHeChinh)
        {
            var otherLinks = await _context.PhuHuynh_HocSinhs
                .Where(r => r.HocSinhId == studentId && r.PhuHuynhId != dto.ParentId && r.LaLienHeChinh)
                .ToListAsync(cancellationToken);

            foreach (var link in otherLinks)
            {
                link.LaLienHeChinh = false;
            }
        }

        var existingRelation = await _context.PhuHuynh_HocSinhs
            .FirstOrDefaultAsync(r => r.HocSinhId == studentId && r.PhuHuynhId == dto.ParentId, cancellationToken);

        if (existingRelation != null)
        {
            existingRelation.QuanHe = string.IsNullOrWhiteSpace(dto.QuanHe) ? "Người giám hộ" : dto.QuanHe.Trim();
            existingRelation.LaLienHeChinh = dto.LaLienHeChinh;
        }
        else
        {
            existingRelation = new PhuHuynh_HocSinh
            {
                Id = Guid.NewGuid().ToString(),
                HocSinhId = studentId,
                PhuHuynhId = dto.ParentId,
                QuanHe = string.IsNullOrWhiteSpace(dto.QuanHe) ? "Người giám hộ" : dto.QuanHe.Trim(),
                LaLienHeChinh = dto.LaLienHeChinh,
                CreatedAt = DateTime.UtcNow
            };
            _context.PhuHuynh_HocSinhs.Add(existingRelation);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new ParentOfStudentDto
        {
            ParentId = parent.Id,
            HoTen = parent.HoTen,
            SoDienThoai = parent.SoDienThoai,
            TaiKhoanId = parent.TaiKhoanId,
            QuanHe = existingRelation.QuanHe,
            LaLienHeChinh = existingRelation.LaLienHeChinh,
            LinkedAt = existingRelation.CreatedAt
        };
    }

    public async Task RemoveParentAsync(string studentId, string parentId, CancellationToken cancellationToken = default)
    {
        var relation = await _context.PhuHuynh_HocSinhs
            .FirstOrDefaultAsync(r => r.HocSinhId == studentId && r.PhuHuynhId == parentId, cancellationToken);

        if (relation == null)
        {
            throw new NotFoundException($"Không tìm thấy liên kết giữa học sinh ({studentId}) và phụ huynh ({parentId}).");
        }

        _context.PhuHuynh_HocSinhs.Remove(relation);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
