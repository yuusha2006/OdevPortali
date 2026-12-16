using System.Security.Claims;
using OdevPortali.Services;

namespace OdevPortali.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    /// <summary>Ad soyad, AppClaimsPrincipalFactory'nin eklediği claim'den okunur.</summary>
    public static string GetAdSoyad(this ClaimsPrincipal user) =>
        user.FindFirstValue(AppClaimsPrincipalFactory.AdSoyadClaim) ?? user.Identity?.Name ?? string.Empty;
}
