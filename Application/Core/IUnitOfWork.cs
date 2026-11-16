namespace Application.Core;

public interface IUnitOfWork : IDisposable
{
    void BeginTransaction();
    Task CommitAsync();
    Task RollbackAsync();
}
