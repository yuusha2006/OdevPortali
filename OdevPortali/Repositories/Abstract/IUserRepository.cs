using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

/// <summary>
/// Kullanıcılar için okuma sorguları. Ekleme, şifre ve rol değiştirme gibi yazma işlemleri
/// Identity'nin UserManager sınıfıyla yapılır (hash, SecurityStamp, normalize alanlar onun işidir).
/// </summary>
public interface IUserRepository : IRepository<AppUser>
{
    Task<AppUser?> GetByEmailAsync(string email);

    /// <summary>Verilen roldeki kullanıcılar (AspNetUserRoles üzerinden).</summary>
    IQueryable<AppUser> QueryInRole(Role role);

    Task<bool> IsInRoleAsync(int userId, Role role);

    /// <summary>Bir yetkiye sahip aktif kullanıcıların Id'leri (Admin her yetkiye sahiptir). Bildirim alıcılarını bulmak için.</summary>
    Task<List<int>> GetIdsWithPermissionAsync(string yetki);
}
