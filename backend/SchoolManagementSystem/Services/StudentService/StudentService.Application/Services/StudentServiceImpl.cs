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
            query = query.Where(s => s.LopId == lopId);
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
        var student = await _context.HocSinhs
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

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

        var id = string.IsNullOrWhiteSpace(dto.Id) ? Guid.NewGuid().ToString() : dto.Id.Trim();

        var exists = await _context.HocSinhs.AnyAsync(s => s.Id == id, cancellationToken);
        if (exists)
        {
            throw new ValidationException($"Học sinh với mã '{id}' đã tồn tại trong hệ thống.");
        }

        var student = new HocSinh
        {
            Id = id,
            TenHocSinh = dto.TenHocSinh.Trim(),
            NgaySinh = dto.NgaySinh,
            GioiTinh = dto.GioiTinh.Trim(),
            DiaChi = dto.DiaChi.Trim(),
            LopId = string.IsNullOrWhiteSpace(dto.LopId) ? null : dto.LopId.Trim(),
            TrangThaiHoc = string.IsNullOrWhiteSpace(dto.TrangThaiHoc) ? "Đang học" : dto.TrangThaiHoc.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.HocSinhs.Add(student);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(student);
    }

    public async Task<StudentDto> UpdateAsync(string id, UpdateStudentDto dto, CancellationToken cancellationToken = default)
    {
        var student = await _context.HocSinhs.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (student == null)
        {
            throw new NotFoundException(nameof(HocSinh), id);
        }

        if (string.IsNullOrWhiteSpace(dto.TenHocSinh))
        {
            throw new ValidationException("Tên học sinh không được để trống.");
        }

        student.TenHocSinh = dto.TenHocSinh.Trim();
        student.NgaySinh = dto.NgaySinh;
        student.GioiTinh = dto.GioiTinh.Trim();
        student.DiaChi = dto.DiaChi.Trim();
        student.LopId = string.IsNullOrWhiteSpace(dto.LopId) ? null : dto.LopId.Trim();
        if (!string.IsNullOrWhiteSpace(dto.TrangThaiHoc))
        {
            student.TrangThaiHoc = dto.TrangThaiHoc.Trim();
        }
        student.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(student);
    }

    private static StudentDto MapToDto(HocSinh s) => new()
    {
        Id = s.Id,
        TenHocSinh = s.TenHocSinh,
        NgaySinh = s.NgaySinh,
        GioiTinh = s.GioiTinh,
        DiaChi = s.DiaChi,
        LopId = s.LopId,
        TrangThaiHoc = s.TrangThaiHoc,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt
    };
}
