using System.Linq.Expressions;

namespace Sehatak.Infrastructure.Repository;

public interface IGenericRepository<TEntity> where TEntity : class
{
    Task<IEnumerable<TEntity>> GetAllAsync();
    Task<TEntity?> GetByIdAsync(int id);
    IQueryable<TEntity> FindByCondition(Expression<Func<TEntity, bool>> expression);
    IQueryable<TEntity> GetAll();
    Task AddAsync(TEntity entity);
    void Update(TEntity entity);
    void Remove(TEntity entity);
    Task<List<TEntity>> ListAsync(Expression<Func<TEntity, bool>> expression);
    Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> expression);
    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> expression);
    Task<int> CountAsync(Expression<Func<TEntity, bool>> expression);
    Task<int> SaveChangesAsync();
    Task AddRangeAsync(IEnumerable<TEntity> entities);
    void UpdateRange(IEnumerable<TEntity> entities);
    void RemoveRange(IEnumerable<TEntity> entities);
}
