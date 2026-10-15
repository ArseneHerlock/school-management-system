using ClassService.Application.Interfaces;
using MediatR;
using SchoolManagementSystem.BuildingBlocks.Caching;

namespace ClassService.Application.Commands
{
    public class DeleteLopCommand : IRequest<bool>
    {
        public Guid Id { get; set; }
    }

    public class DeleteLopCommandHandler : IRequestHandler<DeleteLopCommand, bool>
    {
        private readonly IClassDbContext _context;
        private readonly IRedisCacheService _cache;

        public DeleteLopCommandHandler(IClassDbContext context, IRedisCacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<bool> Handle(DeleteLopCommand request, CancellationToken cancellationToken)
        {
            var lop = await _context.Lops.FindAsync(new object[] { request.Id }, cancellationToken);
            if (lop == null) return false;
            _context.Lops.Remove(lop);
            await _context.SaveChangesAsync(cancellationToken);

            await _cache.RemoveAsync("sms:class:list", cancellationToken);
            await _cache.RemoveAsync($"sms:class:detail:{request.Id}", cancellationToken);

            return true;
        }
    }
}
