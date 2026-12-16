using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class Repository<T> : IRepository<T> where T : class, IEntity
{
    protected readonly AppDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public Repository(AppDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(int id) => await _dbSet.FindAsync(id);

    public async Task<List<T>> GetAllAsync(Expression<Func<T, bool>>? filter = null) =>
        filter is null ? await _dbSet.ToListAsync() : await _dbSet.Where(filter).ToListAsync();

    public async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> filter) =>
        await _dbSet.FirstOrDefaultAsync(filter);

    public async Task<bool> AnyAsync(Expression<Func<T, bool>> filter) => await _dbSet.AnyAsync(filter);

    public async Task<int> CountAsync(Expression<Func<T, bool>>? filter = null) =>
        filter is null ? await _dbSet.CountAsync() : await _dbSet.CountAsync(filter);

    public IQueryable<T> Query() => _dbSet.AsQueryable();

    public Task<PagedList<T>> GetPagedAsync(int page, int pageSize, Func<IQueryable<T>, IQueryable<T>>? query = null)
    {
        var q = query is null ? _dbSet.OrderBy(x => x.Id) : query(_dbSet);
        return q.ToPagedListAsync(page, pageSize);
    }

    public async Task AddAsync(T entity) => await _dbSet.AddAsync(entity);

    public void Update(T entity) => _dbSet.Update(entity);

    public void Remove(T entity) => _dbSet.Remove(entity);
}
