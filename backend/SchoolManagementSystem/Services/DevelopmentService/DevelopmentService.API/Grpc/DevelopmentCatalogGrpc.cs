using DevelopmentService.API.Protos;
using DevelopmentService.Infrastructure.Persistence;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
namespace DevelopmentService.API.Grpc;
public sealed class DevelopmentCatalogGrpc(DevelopmentDbContext db):DevelopmentCatalog.DevelopmentCatalogBase
{
 public override async Task<CriterionReply> GetCriterion(GetCriterionRequest request,ServerCallContext context){if(!Guid.TryParse(request.Id,out var id))throw new RpcException(new Status(StatusCode.InvalidArgument,"Invalid criterion id."));var x=await db.DevelopmentCriteria.FindAsync([id],context.CancellationToken);if(x is null)throw new RpcException(new Status(StatusCode.NotFound,"Criterion not found."));return new CriterionReply{Id=x.Id.ToString(),DomainId=x.DevelopmentDomainId.ToString(),Code=x.Code,Name=x.Name,IsActive=x.IsActive};}
 public override async Task<CriterionListReply> ListCriteria(ListCriteriaRequest request,ServerCallContext context){var page=Math.Max(1,request.Page);var size=Math.Clamp(request.PageSize==0?20:request.PageSize,1,100);var q=db.DevelopmentCriteria.AsNoTracking().Where(x=>x.IsActive);var total=await q.CountAsync(context.CancellationToken);var items=await q.OrderBy(x=>x.Name).Skip((page-1)*size).Take(size).ToListAsync(context.CancellationToken);var r=new CriterionListReply{TotalCount=total};r.Items.AddRange(items.Select(x=>new CriterionReply{Id=x.Id.ToString(),DomainId=x.DevelopmentDomainId.ToString(),Code=x.Code,Name=x.Name,IsActive=x.IsActive}));return r;}
}
