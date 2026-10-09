using LearningService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LearningService.Application.Interfaces;

public interface ILearningDbContext
{
    DbSet<LearningProduct> LearningProducts { get; }
    DbSet<GoodChildRecord> GoodChildRecords { get; }
    DbSet<GoodChildFlower> GoodChildFlowers { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
