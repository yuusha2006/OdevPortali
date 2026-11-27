using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class TeslimRepository : Repository<Teslim>, ITeslimRepository
{
    public TeslimRepository(AppDbContext context) : base(context) { }

    public async Task<List<Teslim>> GetByOdevAsync(int odevId) =>
        await _dbSet.Where(t => t.OdevId == odevId)
                    .Include(t => t.Ogrenci)
                    .OrderBy(t => t.TeslimTarihi)
                    .ToListAsync();

    public async Task<Teslim?> GetOgrenciTeslimiAsync(int odevId, int ogrenciId) =>
        await _dbSet.FirstOrDefaultAsync(t => t.OdevId == odevId && t.OgrenciId == ogrenciId);

    public async Task<List<Teslim>> GetSonTeslimlerAsync(int adet, int? ogretmenId = null)
    {
        var q = _dbSet.Include(t => t.Ogrenci)
                      .Include(t => t.Odev).ThenInclude(o => o.Ders)
                      .AsQueryable();
        if (ogretmenId.HasValue)
            q = q.Where(t => t.Odev.Ders.OgretmenId == ogretmenId.Value);
        return await q.OrderByDescending(t => t.TeslimTarihi).Take(adet).ToListAsync();
    }
}
