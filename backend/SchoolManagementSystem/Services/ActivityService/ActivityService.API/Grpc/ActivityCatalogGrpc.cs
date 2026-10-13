using ActivityService.API.Protos;
using ActivityService.Infrastructure.Persistence;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
namespace ActivityService.API.Grpc;
public sealed class ActivityCatalogGrpc(ActivityDbContext db):ActivityCatalog.ActivityCatalogBase
{
 public override async Task<ActivityReply> GetActivity(GetActivityRequest request,ServerCallContext context){if(!Guid.TryParse(request.Id,out var id))throw new RpcException(new Status(StatusCode.InvalidArgument,"Invalid activity id."));var x=await db.Activities.FindAsync([id],context.CancellationToken);if(x is null)throw new RpcException(new Status(StatusCode.NotFound,"Activity not found."));return new ActivityReply{Id=x.Id.ToString(),Code=x.Code,Name=x.Name,Description=x.Description??"",IsActive=x.IsActive};}
 public override async Task<ActivityListReply> ListActivities(ListActivitiesRequest request,ServerCallContext context){var page=Math.Max(1,request.Page);var size=Math.Clamp(request.PageSize==0?20:request.PageSize,1,100);var q=db.Activities.AsNoTracking().Where(x=>x.IsActive);var total=await q.CountAsync(context.CancellationToken);var items=await q.OrderBy(x=>x.Name).Skip((page-1)*size).Take(size).ToListAsync(context.CancellationToken);var r=new ActivityListReply{TotalCount=total};r.Items.AddRange(items.Select(x=>new ActivityReply{Id=x.Id.ToString(),Code=x.Code,Name=x.Name,Description=x.Description??"",IsActive=x.IsActive}));return r;}
}
