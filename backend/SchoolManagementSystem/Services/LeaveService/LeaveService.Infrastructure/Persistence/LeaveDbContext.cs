using LeaveService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace LeaveService.Infrastructure.Persistence;
public sealed class LeaveDbContext : DbContext
{
    public LeaveDbContext(DbContextOptions<LeaveDbContext> options) : base(options) { }
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LeaveRequest>(e =>
        {
            e.ToTable("LeaveRequests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            e.Property(x => x.Note).HasMaxLength(2000);
            e.Property(x => x.ReviewNote).HasMaxLength(2000);
            e.HasIndex(x => new { x.RequesterUserId, x.Status });
            e.HasIndex(x => new { x.ChildId, x.FromDate, x.ToDate });
        });
    }
}
