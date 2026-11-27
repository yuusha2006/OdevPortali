using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Controllers;

public class AccountController : Controller
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher<Kullanici> _hasher;

    public AccountController(IUnitOfWork uow, IPasswordHasher<Kullanici> hasher)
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

        var kullanici = await _uow.Kullanicilar.GetByEmailAsync(model.Email);
        if (kullanici is null ||
            _hasher.VerifyHashedPassword(kullanici, kullanici.SifreHash, model.Sifre) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        if (!kullanici.AktifMi)
        {
            ModelState.AddModelError(string.Empty, "Hesabınız pasif durumdadır. Yönetici ile iletişime geçiniz.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id.ToString()),
            new(ClaimTypes.Name, kullanici.AdSoyad),
            new(ClaimTypes.Email, kullanici.Email),
            new(ClaimTypes.Role, kullanici.Rol.ToString())
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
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
        if (await _uow.Kullanicilar.AnyAsync(k => k.Email == email))
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi zaten kayıtlı.");
            return View(model);
        }
        if (await _uow.Kullanicilar.AnyAsync(k => k.OgrenciNo == model.OgrenciNo))
        {
            ModelState.AddModelError(nameof(model.OgrenciNo), "Bu öğrenci numarası zaten kayıtlı.");
            return View(model);
        }

        // Dışarıdan kayıt olan herkes "Öğrenci" rolündedir. Öğretmenleri Admin ekler.
        var kullanici = new Kullanici
        {
            AdSoyad = model.AdSoyad.Trim(),
            Email = email,
            OgrenciNo = model.OgrenciNo.Trim(),
            Rol = Rol.Ogrenci
        };
        kullanici.SifreHash = _hasher.HashPassword(kullanici, model.Sifre);

        await _uow.Kullanicilar.AddAsync(kullanici);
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

    public IActionResult AccessDenied() => View();

    private IActionResult YonlendirRoleGore(ClaimsPrincipal user)
    {
        if (user.IsInRole(nameof(Rol.Admin)) || user.IsInRole(nameof(Rol.Ogretmen)))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        return RedirectToAction("Index", "Home");
    }
}
