using Microsoft.AspNetCore.Identity;

namespace OdevPortali.Models.Entities;

/// <summary>
/// Kullanıcı-rol eşlemesi ("AspNetUserRoles" tablosu). Identity'nin varsayılan sınıfına
/// navigation özellikleri eklenir; böylece LINQ ile "rolü öğretmen olan kullanıcılar" sorgulanabilir.
/// </summary>
public class AppUserRole : IdentityUserRole<int>
{
    public AppUser User { get; set; } = null!;
    public AppRole Role { get; set; } = null!;
}
