using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class OdevRepository : Repository<Odev>, IOdevRepository
{
    public OdevRepository(AppDbContext context) : base(context) { }

    public async Task<Odev?> GetDetayAsync(int id) =>
        await _dbSet.Include(o => o.Ders).ThenInclude(d => d.Ogretmen)
                    .Include(o => o.Teslimler)
                    .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<List<Odev>> GetAllWithDersAsync(int? ogretmenId = null)
    {
        var q = _dbSet.Include(o => o.Ders).Include(o => o.Teslimler).AsQueryable();
        if (ogretmenId.HasValue)
            q = q.Where(o => o.Ders.OgretmenId == ogretmenId.Value);
        return await q.OrderByDescending(o => o.TeslimTarihi).ToListAsync();
    }

    public async Task<List<Odev>> GetOgrenciOdevleriAsync(int ogrenciId) =>
        await _dbSet.Where(o => o.Ders.Kayitlar.Any(k => k.OgrenciId == ogrenciId)
                                && o.YayinTarihi <= DateTime.Now)
                    .Include(o => o.Ders)
                    .Include(o => o.Teslimler.Where(t => t.OgrenciId == ogrenciId))
                    .OrderBy(o => o.TeslimTarihi)
                    .ToListAsync();
}
