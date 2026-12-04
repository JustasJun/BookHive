using BookHive.Models;

namespace BookHive.Backend.Repositories;

public interface IRepository<TEntity> where TEntity : BaseEntity
{
    void Add(TEntity entity);
    void Remove(TEntity entity);
    Task SaveAsync();
}
