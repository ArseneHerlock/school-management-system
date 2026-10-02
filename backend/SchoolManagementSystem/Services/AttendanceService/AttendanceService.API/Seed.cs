using AttendanceService.Infrastructure.Data;
using AttendanceService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AttendanceDbContext>(options =>
    options.UseNpgsql("Host=ep-silent-grass-ax8p3v6b-pooler.c-4.us-east-2.aws.neon.tech;Port=5432;Database=kindergartenDB;Username=neondb_owner;Password=npg_TJUcOZ7nyg9z;SslMode=Require;TrustServerCertificate=true"));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AttendanceDbContext>();
    var studentId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    
    if (!db.HocSinhs.Any(h => h.Id == studentId))
    {
        db.HocSinhs.Add(new HocSinh
        {
            Id = studentId,
            TenHocSinh = "Nguyễn Văn A",
            NgaySinh = new DateTime(2015, 1, 1).ToUniversalTime(),
            GioiTinh = "Nam",
            DiaChi = "Hà Nội",
            LopId = Guid.NewGuid(),
            TrangThaiHoc = "Đang học"
        });
        db.SaveChanges();
        Console.WriteLine("Đã tạo học sinh mẫu thành công!");
    }
    else {
        Console.WriteLine("Học sinh mẫu đã tồn tại.");
    }
}
