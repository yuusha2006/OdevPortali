using System.Linq.Expressions;
using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

/// <summary>Tüm entity'ler için ortak (generic) CRUD işlemleri.</summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id);
    Task<List<T>> GetAllAsync(Expression<Func<T, bool>>? filtre = null);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> filtre);
    Task<bool> AnyAsync(Expression<Func<T, bool>> filtre);
    Task<int> CountAsync(Expression<Func<T, bool>>? filtre = null);
    IQueryable<T> Query();
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
