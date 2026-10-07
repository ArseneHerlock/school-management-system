using Grpc.Core;
using ScheduleService.Application.DTOs;
using ScheduleService.Application.Interfaces;

namespace ScheduleService.API.Grpc;

public sealed class ScheduleGrpcService(IScheduleApplicationService service) : ScheduleGrpc.ScheduleGrpcBase
{
    public override async Task<ScheduleReply> GetSchedule(GetScheduleRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.Id, out var id)) throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid schedule ID."));
        try { return Map(await service.GetByIdAsync(id, NormalizeRole(request.Role), null, EmptyToNull(request.ClassId), context.CancellationToken)); }
        catch (Exception ex) when (ex is Application.Exceptions.NotFoundException) { throw new RpcException(new Status(StatusCode.NotFound, ex.Message)); }
    }

    public override async Task<ScheduleListReply> GetSchedules(GetSchedulesRequest request, ServerCallContext context)
    {
        DateOnly? from = ParseDate(request.From); DateOnly? to = ParseDate(request.To);
        var filter = new ScheduleFilter(from, to, EmptyToNull(request.ClassId), EmptyToNull(request.TeacherId), null, null);
        var items = await service.GetAsync(filter, NormalizeRole(request.Role), EmptyToNull(request.TeacherId), context.CancellationToken);
        var reply = new ScheduleListReply(); reply.Items.AddRange(items.Select(Map)); return reply;
    }

    private static ScheduleReply Map(ScheduleDto x)
    {
        var reply = new ScheduleReply { Id = x.Id.ToString(), Title = x.Title, Type = x.Type.ToString(), Date = x.Date.ToString("yyyy-MM-dd"), StartTime = x.StartTime?.ToString("HH:mm") ?? "", EndTime = x.EndTime?.ToString("HH:mm") ?? "", ClassId = x.ClassId ?? "", Status = x.Status.ToString() };
        reply.Teachers.AddRange(x.Teachers.Select(t => new TeacherReply { TeacherId = t.TeacherId, Subject = t.Subject ?? "" }));
        return reply;
    }
    private static DateOnly? ParseDate(string value) => DateOnly.TryParse(value, out var d) ? d : null;
    private static string? EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
    private static string NormalizeRole(string role) => role.Trim().ToLowerInvariant() switch { "admin" or "administrator" => "admin", "teacher" or "giaovien" => "teacher", "parent" or "phuhuynh" => "parent", _ => "parent" };
}
