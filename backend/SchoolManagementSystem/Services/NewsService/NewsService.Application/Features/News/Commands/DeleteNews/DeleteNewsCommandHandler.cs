using MediatR;
using NewsService.Application.Interfaces;
using NewsService.Domain.Interfaces.Repositories;

namespace NewsService.Application.Features.News.Commands.DeleteNews;

public class DeleteNewsCommandHandler : IRequestHandler<DeleteNewsCommand, bool>
{
    private readonly ITinTucRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteNewsCommandHandler(ITinTucRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteNewsCommand request, CancellationToken cancellationToken)
    {
        var tinTuc = await _repository.LayTheoIdAsync(request.Id, cancellationToken);
        if (tinTuc is null) return false;

        tinTuc.Xoa();
        await _unitOfWork.LuuAsync(cancellationToken);
        return true;
    }
}
