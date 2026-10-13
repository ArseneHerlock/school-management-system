using Microsoft.EntityFrameworkCore;
using StudentService.Application.DTOs;
using StudentService.Application.Exceptions;
using StudentService.Application.Interfaces;
using StudentService.Domain.Entities;

namespace StudentService.Application.Services;

public class StudentServiceImpl : IStudentService
{
    private readonly IStudentDbContext _context;

    public StudentServiceImpl(IStudentDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<StudentDto>> GetAllAsync(string? searchTerm = null, string? lopId = null, string? trangThai = null, CancellationToken cancellationToken = default)
    {
        var query = _context.HocSinhs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(s => s.TenHocSinh.ToLower().Contains(term) || s.DiaChi.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(lopId))
        {
            if (!Guid.TryParse(lopId, out var parsedLopId))
            {
                throw new ValidationException("Mã lớp không hợp lệ.");
            }

            query = query.Where(s => s.LopId == parsedLopId);
        }

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            query = query.Where(s => s.TrangThaiHoc == trangThai);
        }

        var students = await query
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);

        return students.Select(MapToDto);
    }

    public async Task<StudentDto> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var studentId))
        {
            throw new ValidationException("Mã học sinh không hợp lệ.");
        }

        var student = await _context.HocSinhs
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == studentId, cancellationToken);

        if (student == null)
        {
            throw new NotFoundException(nameof(HocSinh), id);
        }

        return MapToDto(student);
    }

    public async Task<StudentDto> CreateAsync(CreateStudentDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.TenHocSinh))
        {
            throw new ValidationException("Tên học sinh không được để trống.");
        }

        Guid id;
        if (string.IsNullOrWhiteSpace(dto.Id))
        {
            id = Guid.NewGuid();
        }
        else if (!Guid.TryParse(dto.Id.Trim(), out id))
        {
            throw new ValidationException("Mã học sinh không hợp lệ.");
        }

        Guid? lopId = null;
        if (!string.IsNullOrWhiteSpace(dto.LopId))
        {
            if (!Guid.TryParse(dto.LopId.Trim(), out var parsedLopId))
            {
                throw new ValidationException("Mã lớp không hợp lệ.");
            }
            lopId = parsedLopId;
        }

        var exists = await _context.HocSinhs.AnyAsync(s => s.Id == id, cancellationToken);
        if (exists)
        {
            throw new ValidationException($"Học sinh với mã '{id}' đã tồn tại trong hệ thống.");
        }

        var student = new HocSinh
        {
            Id = id,
            TenHocSinh = dto.TenHocSinh.Trim(),
            NgaySinh = DateTime.SpecifyKind(dto.NgaySinh, DateTimeKind.Utc),
            GioiTinh = dto.GioiTinh.Trim(),
            DiaChi = dto.DiaChi.Trim(),
            LopId = lopId,
            TrangThaiHoc = string.IsNullOrWhiteSpace(dto.TrangThaiHoc) ? "Đang học" : dto.TrangThaiHoc.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.HocSinhs.Add(student);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(student);
    }

    public async Task<StudentDto> UpdateAsync(string id, UpdateStudentDto dto, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var studentId))
        {
            throw new ValidationException("Mã học sinh không hợp lệ.");
        }

        var student = await _context.HocSinhs.FirstOrDefaultAsync(s => s.Id == studentId, cancellationToken);
        if (student == null)
        {
            throw new NotFoundException(nameof(HocSinh), id);
        }

        if (string.IsNullOrWhiteSpace(dto.TenHocSinh))
        {
            throw new ValidationException("Tên học sinh không được để trống.");
        }

        student.TenHocSinh = dto.TenHocSinh.Trim();
        student.NgaySinh = DateTime.SpecifyKind(dto.NgaySinh, DateTimeKind.Utc);
        student.GioiTinh = dto.GioiTinh.Trim();
        student.DiaChi = dto.DiaChi.Trim();
        if (string.IsNullOrWhiteSpace(dto.LopId))
        {
            student.LopId = null;
        }
        else if (!Guid.TryParse(dto.LopId.Trim(), out var parsedLopId))
        {
            throw new ValidationException("Mã lớp không hợp lệ.");
        }
        else
        {
            student.LopId = parsedLopId;
        }
        if (!string.IsNullOrWhiteSpace(dto.TrangThaiHoc))
        {
            student.TrangThaiHoc = dto.TrangThaiHoc.Trim();
        }
        student.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(student);
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(id, out var studentId))
        {
            throw new ValidationException("Mã học sinh không hợp lệ.");
        }

        var student = await _context.HocSinhs.FirstOrDefaultAsync(s => s.Id == studentId, cancellationToken);
        if (student == null)
        {
            throw new NotFoundException(nameof(HocSinh), id);
        }

        var links = await _context.HocSinh_PhuHuynhs.Where(x => x.HocSinhId == studentId).ToListAsync(cancellationToken);
        _context.HocSinh_PhuHuynhs.RemoveRange(links);
        _context.HocSinhs.Remove(student);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static StudentDto MapToDto(HocSinh s) => new()
    {
        Id = s.Id.ToString(),
        TenHocSinh = s.TenHocSinh,
        NgaySinh = s.NgaySinh,
        GioiTinh = s.GioiTinh,
        DiaChi = s.DiaChi,
        LopId = s.LopId?.ToString(),
        TrangThaiHoc = s.TrangThaiHoc,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt
    };
}
