using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OdevPortali.Extensions;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Controllers;

public class AccountController : Controller
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher<AppUser> _hasher;

    public AccountController(IUnitOfWork uow, IPasswordHasher<AppUser> hasher)
    {
        _uow = uow;
        _hasher = hasher;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return YonlendirRoleGore(User);
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var kullanici = await _uow.Users.GetByEmailAsync(model.Email);
        if (kullanici is null ||
            _hasher.VerifyHashedPassword(kullanici, kullanici.PasswordHash, model.Sifre) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        if (!kullanici.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Hesabınız pasif durumdadır. Yönetici ile iletişime geçiniz.");
            return View(model);
        }

        var principal = await GirisYapAsync(kullanici, new AuthenticationProperties
        {
            IsPersistent = model.BeniHatirla,   // "Beni hatırla" => kalıcı cookie
            ExpiresUtc = model.BeniHatirla ? DateTimeOffset.UtcNow.AddDays(7) : null
        });

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return YonlendirRoleGore(principal);
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim().ToLowerInvariant();
        if (await _uow.Users.AnyAsync(k => k.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi zaten kayıtlı.");
            return View(model);
        }
        if (await _uow.Users.AnyAsync(k => k.StudentNumber == model.OgrenciNo))
        {
            ModelState.AddModelError(nameof(model.OgrenciNo), "Bu öğrenci numarası zaten kayıtlı.");
            return View(model);
        }

        // Dışarıdan kayıt olan herkes "Öğrenci" rolündedir. Öğretmenleri Admin ekler.
        var kullanici = new AppUser
        {
            FullName = model.AdSoyad.Trim(),
            Email = email,
            StudentNumber = model.OgrenciNo.Trim(),
            Role = Role.Student
        };
        kullanici.PasswordHash = _hasher.HashPassword(kullanici, model.Sifre);

        await _uow.Users.AddAsync(kullanici);
        await _uow.SaveAsync();

        TempData["Basari"] = "Kaydınız oluşturuldu. Şimdi giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // ---------- Profil ----------

    [Authorize, HttpGet]
    public async Task<IActionResult> Profil()
    {
        var k = await _uow.Users.GetByIdAsync(User.GetUserId());
        if (k is null) return NotFound();
        return View(ProfilSayfasi(k, new ProfilBilgiViewModel { AdSoyad = k.FullName }));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ProfilGuncelle([Bind(Prefix = "Bilgi")] ProfilBilgiViewModel model)
    {
        var k = await _uow.Users.GetByIdAsync(User.GetUserId());
        if (k is null) return NotFound();
        if (!ModelState.IsValid) return View(nameof(Profil), ProfilSayfasi(k, model));

        k.FullName = model.AdSoyad.Trim();
        _uow.Users.Update(k);
        await _uow.SaveAsync();

        // Üst menüdeki ad, cookie'deki claim'den okunur; cookie yenilenir
        var mevcut = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await GirisYapAsync(k, mevcut.Properties ?? new AuthenticationProperties());

        TempData["Basari"] = "Bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir([Bind(Prefix = "Sifre")] SifreDegistirViewModel model)
    {
        var k = await _uow.Users.GetByIdAsync(User.GetUserId());
        if (k is null) return NotFound();

        if (ModelState.IsValid &&
            _hasher.VerifyHashedPassword(k, k.PasswordHash, model.MevcutSifre) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("Sifre.MevcutSifre", "Mevcut şifre hatalı.");
        }
        if (!ModelState.IsValid)
        {
            var sayfa = ProfilSayfasi(k, new ProfilBilgiViewModel { AdSoyad = k.FullName });
            return View(nameof(Profil), sayfa);
        }

        k.PasswordHash = _hasher.HashPassword(k, model.YeniSifre);
        _uow.Users.Update(k);
        await _uow.SaveAsync();

        TempData["Basari"] = "Şifreniz değiştirildi. Bir sonraki girişte yeni şifrenizi kullanın.";
        return RedirectToAction(nameof(Profil));
    }

    private static ProfilSayfaViewModel ProfilSayfasi(AppUser k, ProfilBilgiViewModel bilgi) => new()
    {
        Bilgi = bilgi,
        Email = k.Email,
        RolAdi = k.Role switch { Role.Admin => "Yönetici", Role.Teacher => "Öğretmen", _ => "Öğrenci" },
        OgrenciNo = k.StudentNumber,
        KayitTarihi = k.CreatedAt
    };

    /// <summary>Kullanıcının claim'leriyle kimlik doğrulama cookie'sini oluşturur.</summary>
    private async Task<ClaimsPrincipal> GirisYapAsync(AppUser kullanici, AuthenticationProperties props)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id.ToString()),
            new(ClaimTypes.Name, kullanici.FullName),
            new(ClaimTypes.Email, kullanici.Email),
            new(ClaimTypes.Role, kullanici.Role.ToString())
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);
        return principal;
    }

    public IActionResult AccessDenied() => View();

    private IActionResult YonlendirRoleGore(ClaimsPrincipal user)
    {
        if (user.IsInRole(nameof(Role.Admin)) || user.IsInRole(nameof(Role.Teacher)))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        return RedirectToAction("Index", "Home");
    }
}
