using System.Linq.Expressions;
using OdevPortali.Models;
using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

/// <summary>Tüm entity'ler için ortak (generic) CRUD işlemleri.</summary>
public interface IRepository<T> where T : class, IEntity
{
    Task<T?> GetByIdAsync(int id);
    Task<List<T>> GetAllAsync(Expression<Func<T, bool>>? filter = null);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> filter);
    Task<bool> AnyAsync(Expression<Func<T, bool>> filter);
    Task<int> CountAsync(Expression<Func<T, bool>>? filter = null);
    IQueryable<T> Query();

    /// <summary>
    /// Kayıtları sayfa sayfa getirir. <paramref name="query"/> ile filtre, Include ve sıralama eklenir;
    /// verilmezse Id'ye göre sıralanır.
    /// </summary>
    Task<PagedList<T>> GetPagedAsync(int page, int pageSize, Func<IQueryable<T>, IQueryable<T>>? query = null);

    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
