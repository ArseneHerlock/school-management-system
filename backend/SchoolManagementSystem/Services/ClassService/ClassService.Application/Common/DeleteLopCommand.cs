using ClassService.Application.Interfaces;
using MediatR;

namespace ClassService.Application.Commands
{
    public class DeleteLopCommand : IRequest<bool>
    {
        public Guid Id { get; set; }
    }

    public class DeleteLopCommandHandler : IRequestHandler<DeleteLopCommand, bool>
    {
        private readonly IClassDbContext _context;
        public DeleteLopCommandHandler(IClassDbContext context) => _context = context;

        public async Task<bool> Handle(DeleteLopCommand request, CancellationToken cancellationToken)
        {
            var lop = await _context.Lops.FindAsync(new object[] { request.Id }, cancellationToken);
            if (lop == null) return false;
            _context.Lops.Remove(lop);
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
