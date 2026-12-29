using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Sehatak.Infrastructure.Persistence;
using Sehatak.Infrastructure.Repository;

namespace Sehatak.Infrastructure.UnitOfWork;

public class UnitOfWork(ApplicationDbContext context) : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = new();
    private IDbContextTransaction? _transaction;
    private bool _disposed;

    public IGenericRepository<TEntity> GetRepository<TEntity>() where TEntity : class
    {
        var type = typeof(TEntity);

        if (_repositories.TryGetValue(type, out var existing))
            return (IGenericRepository<TEntity>)existing;

        var repository = new GenericRepository<TEntity>(context);
        _repositories[type] = repository;
        return repository;
    }

    public async Task<int> SaveChangesAsync()
    {
        return await context.SaveChangesAsync();
    }

    public async Task BeginTransactionAsync()
    {
        _transaction = await context.Database.BeginTransactionAsync();
    }

    public async Task CommitAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.CommitAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, string? lockName = null)
    {
        // Already inside a transaction: join it. PostgreSQL keeps the lock until that transaction ends.
        if (context.Database.CurrentTransaction != null)
        {
            await LockAsync(lockName);
            return await work();
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        await LockAsync(lockName);
        var result = await work();
        await transaction.CommitAsync();
        return result;
    }

    private async Task LockAsync(string? lockName)
    {
        if (lockName != null)
            await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({lockName}, 0))");
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _transaction?.Dispose();
            context.Dispose();
            _disposed = true;
        }

        GC.SuppressFinalize(this);
    }
}
