using Microsoft.EntityFrameworkCore;
using ParentService.API.GrpcServices;
using ParentService.Application;
using ParentService.Infrastructure;
using ParentService.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddGrpc();
builder.Services.AddOpenApi();

// Register Clean Architecture layers
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Auto-migrate or ensure database tables are created in PostgreSQL
using (var scope = app.Services.CreateScope())
{
    try
    {
        var context = scope.ServiceProvider.GetRequiredService<ParentDbContext>();
        context.Database.EnsureCreated();

        // Tự động bổ sung các cột mới vào bảng PhuHuynh nếu cơ sở dữ liệu đã tồn tại từ trước
        var alterSql = @"
            ALTER TABLE ""PhuHuynh""
                ADD COLUMN IF NOT EXISTS ""Email"" VARCHAR(150) NULL,
                ADD COLUMN IF NOT EXISTS ""DiaChi"" VARCHAR(500) NULL,
                ADD COLUMN IF NOT EXISTS ""MoiQuanHe"" VARCHAR(50) NULL,
                ADD COLUMN IF NOT EXISTS ""NgheNghiep"" VARCHAR(150) NULL,
                ADD COLUMN IF NOT EXISTS ""NoiLamViec"" VARCHAR(250) NULL,
                ADD COLUMN IF NOT EXISTS ""CCCD"" VARCHAR(20) NULL,
                ADD COLUMN IF NOT EXISTS ""NgaySinh"" TIMESTAMP WITH TIME ZONE NULL,
                ADD COLUMN IF NOT EXISTS ""GioiTinh"" VARCHAR(10) NULL;";
        context.Database.ExecuteSqlRaw(alterSql);
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Lỗi trong quá trình khởi tạo cơ sở dữ liệu ParentService.");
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
app.MapGrpcService<ParentGrpcService>();
app.MapGet("/", () => "ParentService API & gRPC Service is running.");

app.Run();
