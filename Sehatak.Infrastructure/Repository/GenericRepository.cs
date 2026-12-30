using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Sehatak.Infrastructure.Persistence;

namespace Sehatak.Infrastructure.Repository;

public class GenericRepository<TEntity>(ApplicationDbContext context) : IGenericRepository<TEntity>
    where TEntity : class
{
    // The screens read longer lists page by page
    private const int MaxListLength = 1000;

    private readonly DbSet<TEntity> _dbSet = context.Set<TEntity>();

    public async Task<IEnumerable<TEntity>> GetAllAsync()
    {
        return await _dbSet.AsNoTracking().OrderBy(e => EF.Property<int>(e, "Id")).Take(MaxListLength).ToListAsync();
    }

    public async Task<TEntity?> GetByIdAsync(int id)
    {
        return await _dbSet.FindAsync(id);
    }

    public IQueryable<TEntity> FindByCondition(Expression<Func<TEntity, bool>> expression)
    {
        return _dbSet.Where(expression).AsNoTracking();
    }

    public IQueryable<TEntity> GetAll()
    {
        return _dbSet.AsQueryable();
    }

    public async Task AddAsync(TEntity entity)
    {
        await _dbSet.AddAsync(entity);
    }

    public void Update(TEntity entity)
    {
        _dbSet.Update(entity);
    }

    public void Remove(TEntity entity)
    {
        _dbSet.Remove(entity);
    }

    public Task<List<TEntity>> ListAsync(Expression<Func<TEntity, bool>> expression) =>
        FindByCondition(expression).ToListAsync();

    public Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> expression) =>
        FindByCondition(expression).FirstOrDefaultAsync();

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> expression) => _dbSet.AnyAsync(expression);

    public Task<int> CountAsync(Expression<Func<TEntity, bool>> expression) => _dbSet.CountAsync(expression);

    public async Task<int> SaveChangesAsync()
    {
        return await context.SaveChangesAsync();
    }

    public async Task AddRangeAsync(IEnumerable<TEntity> entities)
    {
        await _dbSet.AddRangeAsync(entities);
    }

    public void UpdateRange(IEnumerable<TEntity> entities)
    {
        _dbSet.UpdateRange(entities);
    }

    public void RemoveRange(IEnumerable<TEntity> entities)
    {
        _dbSet.RemoveRange(entities);
    }
}
