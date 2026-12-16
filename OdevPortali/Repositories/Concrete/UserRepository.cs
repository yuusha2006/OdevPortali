using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class UserRepository : Repository<AppUser>, IUserRepository
{
    public UserRepository(AppDbContext context) : base(context) { }

    // Identity e-postayı büyük harfe çevrilmiş haliyle (NormalizedEmail) indeksler
    public async Task<AppUser?> GetByEmailAsync(string email) =>
        await _dbSet.FirstOrDefaultAsync(u => u.NormalizedEmail == email.Trim().ToUpperInvariant());

    public IQueryable<AppUser> QueryInRole(Role role)
    {
        var rolAdi = role.ToString();
        return _dbSet.Where(u => u.UserRoles.Any(ur => ur.Role.Name == rolAdi));
    }

    public Task<bool> IsInRoleAsync(int userId, Role role) =>
        QueryInRole(role).AnyAsync(u => u.Id == userId);

    public Task<List<int>> GetIdsWithPermissionAsync(string yetki)
    {
        // Yetki rolün claim'i olarak AspNetRoleClaims'te durur; Admin rolü her yetkiye sahip sayılır
        var adminRolu = nameof(Role.Admin);
        return _dbSet
            .Where(u => u.IsActive && u.UserRoles.Any(ur =>
                ur.Role.Name == adminRolu ||
                _context.RoleClaims.Any(c => c.RoleId == ur.RoleId && c.ClaimType == Yetkiler.ClaimTuru && c.ClaimValue == yetki)))
            .Select(u => u.Id)
            .ToListAsync();
    }
}
