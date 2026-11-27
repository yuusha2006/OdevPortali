using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class KullaniciRepository : Repository<Kullanici>, IKullaniciRepository
{
    public KullaniciRepository(AppDbContext context) : base(context) { }

    public async Task<Kullanici?> GetByEmailAsync(string email) =>
        await _dbSet.FirstOrDefaultAsync(k => k.Email == email.Trim().ToLowerInvariant());
}
