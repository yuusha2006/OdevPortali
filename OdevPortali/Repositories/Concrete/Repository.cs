using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly AppDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public Repository(AppDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(int id) => await _dbSet.FindAsync(id);

    public async Task<List<T>> GetAllAsync(Expression<Func<T, bool>>? filtre = null) =>
        filtre is null ? await _dbSet.ToListAsync() : await _dbSet.Where(filtre).ToListAsync();

    public async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> filtre) =>
        await _dbSet.FirstOrDefaultAsync(filtre);

    public async Task<bool> AnyAsync(Expression<Func<T, bool>> filtre) => await _dbSet.AnyAsync(filtre);

    public async Task<int> CountAsync(Expression<Func<T, bool>>? filtre = null) =>
        filtre is null ? await _dbSet.CountAsync() : await _dbSet.CountAsync(filtre);

    public IQueryable<T> Query() => _dbSet.AsQueryable();

    public Task<SayfaliListe<T>> SayfalaAsync(int sayfa, int sayfaBoyutu, Func<IQueryable<T>, IQueryable<T>>? sorgu = null)
    {
        var q = sorgu is null ? _dbSet.OrderBy(x => x.Id) : sorgu(_dbSet);
        return q.SayfalaAsync(sayfa, sayfaBoyutu);
    }

    public async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);

    public void Update(T entity) => _dbSet.Update(entity);

    public void Remove(T entity) => _dbSet.Remove(entity);
}
