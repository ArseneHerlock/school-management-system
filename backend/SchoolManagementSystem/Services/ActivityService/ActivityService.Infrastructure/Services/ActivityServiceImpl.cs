using ActivityService.Application.Abstractions;
using ActivityService.Application.DTOs;
using ActivityService.Domain.Entities;
using ActivityService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace ActivityService.Infrastructure.Services;
public sealed class ActivityServiceImpl(ActivityDbContext db) : IActivityService
{
 private static ActivityResponse Map(Activity x) => new(x.Id,x.Code,x.Name,x.Description,x.Instructions,x.MinAgeMonths,x.MaxAgeMonths,x.IsActive,x.CreatedAt,x.DevelopmentCriteria.Select(c=>new ActivityCriterionResponse(c.Id,c.DevelopmentCriterionId,c.ObservationGuide)).ToList());
 public async Task<(IReadOnlyList<ActivityResponse> Items,int Total)> GetAllAsync(int page,int pageSize,string? search,bool includeInactive,CancellationToken ct) {
  page=Math.Max(1,page); pageSize=Math.Clamp(pageSize,1,100);
  var q=db.Activities.Include(x=>x.DevelopmentCriteria).AsQueryable();
  if(!includeInactive) q=q.Where(x=>x.IsActive);
  if(!string.IsNullOrWhiteSpace(search)) q=q.Where(x=>x.Name.Contains(search)||x.Code.Contains(search));
  var total=await q.CountAsync(ct); var items=await q.OrderBy(x=>x.Name).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);
  return(items.Select(Map).ToList(),total);
 }
 public async Task<ActivityResponse?> GetByIdAsync(Guid id,CancellationToken ct){var x=await db.Activities.Include(a=>a.DevelopmentCriteria).FirstOrDefaultAsync(a=>a.Id==id,ct);return x is null?null:Map(x);}
 public async Task<ActivityResponse> CreateAsync(CreateActivityRequest r,CancellationToken ct){
  if(string.IsNullOrWhiteSpace(r.Code)||string.IsNullOrWhiteSpace(r.Name)) throw new ArgumentException("Code and Name are required.");
  if(r.MinAgeMonths<0||r.MaxAgeMonths<0||(r.MinAgeMonths.HasValue&&r.MaxAgeMonths.HasValue&&r.MinAgeMonths>r.MaxAgeMonths)) throw new ArgumentException("Invalid age range.");
  var x=new Activity{Code=r.Code.Trim(),Name=r.Name.Trim(),Description=r.Description,Instructions=r.Instructions,MinAgeMonths=r.MinAgeMonths,MaxAgeMonths=r.MaxAgeMonths};
  db.Activities.Add(x); await db.SaveChangesAsync(ct); return Map(x);
 }
 public async Task<bool> UpdateAsync(Guid id,UpdateActivityRequest r,CancellationToken ct){var x=await db.Activities.Include(a=>a.DevelopmentCriteria).FirstOrDefaultAsync(a=>a.Id==id,ct);if(x is null)return false;
  if(string.IsNullOrWhiteSpace(r.Code)||string.IsNullOrWhiteSpace(r.Name))throw new ArgumentException("Code and Name are required.");
  if(r.MinAgeMonths<0||r.MaxAgeMonths<0||(r.MinAgeMonths.HasValue&&r.MaxAgeMonths.HasValue&&r.MinAgeMonths>r.MaxAgeMonths))throw new ArgumentException("Invalid age range.");
  x.Code=r.Code.Trim();x.Name=r.Name.Trim();x.Description=r.Description;x.Instructions=r.Instructions;x.MinAgeMonths=r.MinAgeMonths;x.MaxAgeMonths=r.MaxAgeMonths;x.IsActive=r.IsActive;await db.SaveChangesAsync(ct);return true;}
 public async Task<bool> DeleteAsync(Guid id,CancellationToken ct){var x=await db.Activities.FindAsync([id],ct);if(x is null)return false;db.Activities.Remove(x);await db.SaveChangesAsync(ct);return true;}
 public async Task<bool> SetActiveAsync(Guid id,bool active,CancellationToken ct){var x=await db.Activities.FindAsync([id],ct);if(x is null)return false;x.IsActive=active;await db.SaveChangesAsync(ct);return true;}
 public async Task<bool> LinkCriterionAsync(Guid id,LinkCriterionRequest r,CancellationToken ct){var x=await db.Activities.FindAsync([id],ct);if(x is null)return false;
  if(await db.ActivityDevelopmentCriteria.AnyAsync(c=>c.ActivityId==id&&c.DevelopmentCriterionId==r.DevelopmentCriterionId,ct))return true;
  db.ActivityDevelopmentCriteria.Add(new ActivityDevelopmentCriterion{ActivityId=id,DevelopmentCriterionId=r.DevelopmentCriterionId,ObservationGuide=r.ObservationGuide});await db.SaveChangesAsync(ct);return true;}
 public async Task<bool> UnlinkCriterionAsync(Guid id,Guid criterionId,CancellationToken ct){var x=await db.ActivityDevelopmentCriteria.FirstOrDefaultAsync(c=>c.ActivityId==id&&c.DevelopmentCriterionId==criterionId,ct);if(x is null)return false;db.Remove(x);await db.SaveChangesAsync(ct);return true;}
}
