using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class DersRepository : Repository<Ders>, IDersRepository
{
    public DersRepository(AppDbContext context) : base(context) { }

    public async Task<List<Ders>> GetAllWithOgretmenAsync() =>
        await _dbSet.Include(d => d.Ogretmen)
                    .Include(d => d.Kayitlar)
                    .OrderBy(d => d.Kod)
                    .ToListAsync();

    public async Task<List<Ders>> GetByOgretmenAsync(int ogretmenId) =>
        await _dbSet.Where(d => d.OgretmenId == ogretmenId)
                    .Include(d => d.Kayitlar)
                    .OrderBy(d => d.Kod)
                    .ToListAsync();

    public async Task<List<Ders>> GetByOgrenciAsync(int ogrenciId) =>
        await _dbSet.Where(d => d.Kayitlar.Any(k => k.OgrenciId == ogrenciId))
                    .Include(d => d.Ogretmen)
                    .OrderBy(d => d.Kod)
                    .ToListAsync();
}
