using System.Linq.Expressions;
using OdevPortali.Models;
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

    /// <summary>
    /// Kayıtları sayfa sayfa getirir. <paramref name="sorgu"/> ile filtre, Include ve sıralama eklenir;
    /// verilmezse Id'ye göre sıralanır.
    /// </summary>
    Task<SayfaliListe<T>> SayfalaAsync(int sayfa, int sayfaBoyutu, Func<IQueryable<T>, IQueryable<T>>? sorgu = null);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
