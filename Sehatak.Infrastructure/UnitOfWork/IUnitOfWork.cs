using Sehatak.Infrastructure.Repository;

namespace Sehatak.Infrastructure.UnitOfWork;

public interface IUnitOfWork : IDisposable
{
    IGenericRepository<TEntity> GetRepository<TEntity>() where TEntity : class;
    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitAsync();
    Task RollbackAsync();

    /// <summary>
    /// Runs the work in one transaction. With a lock name, only one request at a time holds that name,
    /// so a "check, then insert" can't be overtaken by a simultaneous request.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, string? lockName = null);
}
