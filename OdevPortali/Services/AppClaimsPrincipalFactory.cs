using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using OdevPortali.Models.Entities;

namespace OdevPortali.Services;

/// <summary>
/// Giriş yapılınca cookie'ye yazılacak claim'leri üretir. Identity varsayılan olarak Id, kullanıcı adı (e-posta),
/// SecurityStamp ve rolleri ekler; menüde gösterilen ad soyad için "AdSoyad" claim'i de burada eklenir.
/// </summary>
public class AppClaimsPrincipalFactory : UserClaimsPrincipalFactory<AppUser, AppRole>
{
    public const string AdSoyadClaim = "AdSoyad";

    public AppClaimsPrincipalFactory(UserManager<AppUser> userManager, RoleManager<AppRole> roleManager,
        IOptions<IdentityOptions> options) : base(userManager, roleManager, options) { }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(AdSoyadClaim, user.FullName));
        return identity;
    }
}
