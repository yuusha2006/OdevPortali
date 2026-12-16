using System.Security.Claims;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Services;

namespace OdevPortali.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    /// <summary>Ad soyad, AppClaimsPrincipalFactory'nin eklediği claim'den okunur.</summary>
    public static string GetAdSoyad(this ClaimsPrincipal user) =>
        user.FindFirstValue(AppClaimsPrincipalFactory.AdSoyadClaim) ?? user.Identity?.Name ?? string.Empty;

    /// <summary>
    /// Kullanıcının bir yetkisi var mı? Admin her yetkiye sahiptir; diğerleri için rolünden gelen
    /// "Yetki" claim'ine bakılır. Menü ve buton gizlemede kullanılır; asıl kontrol [Authorize(Policy)] ile yapılır.
    /// </summary>
    public static bool YetkisiVar(this ClaimsPrincipal user, string yetki) =>
        user.IsInRole(nameof(Role.Admin)) || user.HasClaim(Yetkiler.ClaimTuru, yetki);
}
