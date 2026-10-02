namespace NewsService.Application.Interfaces;

public interface IUnitOfWork
{
    Task<int> LuuAsync(CancellationToken ct = default);
}
