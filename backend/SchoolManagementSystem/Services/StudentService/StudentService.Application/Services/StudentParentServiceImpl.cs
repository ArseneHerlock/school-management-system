using Microsoft.EntityFrameworkCore;
using StudentService.Application.DTOs;
using StudentService.Application.Exceptions;
using StudentService.Application.Interfaces;
using StudentService.Domain.Entities;

namespace StudentService.Application.Services;

public class StudentParentServiceImpl : IStudentParentService
{
    private readonly IStudentDbContext _context;
    private readonly IParentGrpcClient _parentGrpcClient;

    public StudentParentServiceImpl(IStudentDbContext context, IParentGrpcClient parentGrpcClient)
    {
        _context = context;
        _parentGrpcClient = parentGrpcClient;
    }

    public async Task<IEnumerable<ParentOfStudentDto>> GetParentsByStudentIdAsync(string studentId, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(studentId, out var parsedStudentId))
        {
            throw new ValidationException("Mã học sinh không hợp lệ.");
        }

        var studentExists = await _context.HocSinhs.AnyAsync(s => s.Id == parsedStudentId, cancellationToken);
        if (!studentExists)
        {
            throw new NotFoundException(nameof(HocSinh), studentId);
        }

        var relations = await _context.HocSinh_PhuHuynhs
            .AsNoTracking()
            .Where(r => r.HocSinhId == parsedStudentId)
            .OrderByDescending(r => r.LaLienHeChinh)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        if (!relations.Any())
        {
            return Enumerable.Empty<ParentOfStudentDto>();
        }

        var parentIds = relations.Select(r => r.PhuHuynhId).Distinct();
        var parentDict = await _parentGrpcClient.GetParentsByIdsAsync(parentIds, cancellationToken);

        return relations.Select(r =>
        {
            parentDict.TryGetValue(r.PhuHuynhId, out var parentInfo);
            return new ParentOfStudentDto
            {
                ParentId = r.PhuHuynhId,
                HoTen = parentInfo?.HoTen ?? "N/A",
                SoDienThoai = parentInfo?.SoDienThoai ?? "N/A",
                TaiKhoanId = parentInfo?.TaiKhoanId,
                QuanHe = r.QuanHe,
                LaLienHeChinh = r.LaLienHeChinh,
                LinkedAt = r.CreatedAt
            };
        });
    }

    public async Task<IEnumerable<StudentOfParentDto>> GetStudentsByParentIdAsync(string parentId, CancellationToken cancellationToken = default)
    {
        var parentExists = await _parentGrpcClient.CheckParentExistsAsync(parentId, cancellationToken);
        if (!parentExists)
        {
            throw new NotFoundException($"Không tìm thấy phụ huynh với mã {parentId}.");
        }

        var relations = await _context.HocSinh_PhuHuynhs
            .AsNoTracking()
            .Include(r => r.HocSinh)
            .Where(r => r.PhuHuynhId == parentId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return relations.Select(r => new StudentOfParentDto
        {
            StudentId = r.HocSinhId.ToString(),
            TenHocSinh = r.HocSinh.TenHocSinh,
            NgaySinh = r.HocSinh.NgaySinh,
            GioiTinh = r.HocSinh.GioiTinh,
            DiaChi = r.HocSinh.DiaChi,
            LopId = r.HocSinh.LopId?.ToString(),
            TrangThaiHoc = r.HocSinh.TrangThaiHoc,
            QuanHe = r.QuanHe,
            LaLienHeChinh = r.LaLienHeChinh,
            LinkedAt = r.CreatedAt
        });
    }

    public async Task<ParentOfStudentDto> AssignParentAsync(string studentId, AssignParentDto dto, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(studentId, out var parsedStudentId))
        {
            throw new ValidationException("Mã học sinh không hợp lệ.");
        }

        var student = await _context.HocSinhs.FirstOrDefaultAsync(s => s.Id == parsedStudentId, cancellationToken);
        if (student == null)
        {
            throw new NotFoundException(nameof(HocSinh), studentId);
        }

        var parent = await _parentGrpcClient.GetParentByIdAsync(dto.ParentId, cancellationToken);
        if (parent == null)
        {
            throw new NotFoundException($"Không tìm thấy phụ huynh với mã {dto.ParentId}.");
        }

        // Nếu đặt làm liên hệ chính, bỏ cờ liên hệ chính của các phụ huynh khác thuộc học sinh này
        if (dto.LaLienHeChinh)
        {
            var otherLinks = await _context.HocSinh_PhuHuynhs
                .Where(r => r.HocSinhId == parsedStudentId && r.PhuHuynhId != dto.ParentId && r.LaLienHeChinh)
                .ToListAsync(cancellationToken);

            foreach (var link in otherLinks)
            {
                link.LaLienHeChinh = false;
            }
        }

        var existingRelation = await _context.HocSinh_PhuHuynhs
            .FirstOrDefaultAsync(r => r.HocSinhId == parsedStudentId && r.PhuHuynhId == dto.ParentId, cancellationToken);

        if (existingRelation != null)
        {
            existingRelation.QuanHe = string.IsNullOrWhiteSpace(dto.QuanHe) ? "Người giám hộ" : dto.QuanHe.Trim();
            existingRelation.LaLienHeChinh = dto.LaLienHeChinh;
        }
        else
        {
            existingRelation = new HocSinh_PhuHuynh
            {
                Id = Guid.NewGuid().ToString(),
                HocSinhId = parsedStudentId,
                PhuHuynhId = dto.ParentId,
                QuanHe = string.IsNullOrWhiteSpace(dto.QuanHe) ? "Người giám hộ" : dto.QuanHe.Trim(),
                LaLienHeChinh = dto.LaLienHeChinh,
                CreatedAt = DateTime.UtcNow
            };
            _context.HocSinh_PhuHuynhs.Add(existingRelation);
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
        if (!Guid.TryParse(studentId, out var parsedStudentId))
        {
            throw new ValidationException("Mã học sinh không hợp lệ.");
        }

        var relation = await _context.HocSinh_PhuHuynhs
            .FirstOrDefaultAsync(r => r.HocSinhId == parsedStudentId && r.PhuHuynhId == parentId, cancellationToken);

        if (relation == null)
        {
            throw new NotFoundException($"Không tìm thấy liên kết giữa học sinh ({studentId}) và phụ huynh ({parentId}).");
        }

        _context.HocSinh_PhuHuynhs.Remove(relation);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
