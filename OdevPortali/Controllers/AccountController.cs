using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Extensions;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Controllers;

/// <summary>
/// Üyelik işlemleri ASP.NET Core Identity ile yapılır:
/// UserManager kullanıcıyı oluşturur/günceller ve şifreyi hash'ler,
/// SignInManager şifreyi doğrular ve oturum cookie'sini yazar/siler.
/// </summary>
public class AccountController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IUnitOfWork _uow;

    public AccountController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, IUnitOfWork uow)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _uow = uow;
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

        var kullanici = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (kullanici is null)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Şifre kontrolü: hatalı denemeler sayılır, 5. hatada hesap 5 dakika kilitlenir
        var sonuc = await _signInManager.CheckPasswordSignInAsync(kullanici, model.Sifre, lockoutOnFailure: true);
        if (sonuc.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yapıldı. Hesabınız birkaç dakikalığına kilitlendi.");
            return View(model);
        }
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }
        if (!kullanici.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Hesabınız pasif durumdadır. Yönetici ile iletişime geçiniz.");
            return View(model);
        }

        // Cookie'yi yazar; "Beni hatırla" işaretliyse cookie tarayıcı kapansa da kalır
        await _signInManager.SignInAsync(kullanici, isPersistent: model.BeniHatirla);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        // Yönlendirme için kullanıcının claim'leri (rol + yetkiler) üretilir; cookie'ye yazılanla aynıdır
        return YonlendirRoleGore(await _signInManager.CreateUserPrincipalAsync(kullanici));
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        await SiniflariDoldur();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (ModelState.IsValid && !await _uow.Classrooms.AnyAsync(s => s.Id == model.SinifId))
            ModelState.AddModelError(nameof(model.SinifId), "Geçerli bir sınıf seçiniz.");
        if (!ModelState.IsValid) return await KayitFormu(model);

        var ogrenciNo = model.OgrenciNo.Trim();
        if (await _uow.Users.AnyAsync(k => k.StudentNumber == ogrenciNo))
        {
            ModelState.AddModelError(nameof(model.OgrenciNo), "Bu öğrenci numarası zaten kayıtlı.");
            return await KayitFormu(model);
        }

        var email = model.Email.Trim().ToLowerInvariant();
        var kullanici = new AppUser
        {
            UserName = email,          // Identity'de kullanıcı adı olarak e-posta kullanılır
            Email = email,
            FullName = model.AdSoyad.Trim(),
            StudentNumber = ogrenciNo,
            ClassroomId = model.SinifId // öğrenci sınıfına açılan derslere kendiliğinden kayıtlı olur
        };

        // CreateAsync: e-posta tekrarı ve şifre kurallarını kontrol eder, şifreyi hash'leyip kaydeder
        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            HatalariEkle(sonuc, nameof(model.Sifre));
            return await KayitFormu(model);
        }

        // Dışarıdan kayıt olan herkes "Student" rolündedir. Öğretmenleri Admin ekler.
        await _userManager.AddToRoleAsync(kullanici, nameof(Role.Student));

        TempData["Basari"] = "Kaydınız oluşturuldu. Şimdi giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ---------- Profil ----------

    [Authorize, HttpGet]
    public async Task<IActionResult> Profil()
    {
        var k = await _userManager.GetUserAsync(User);
        if (k is null) return NotFound();
        return View(await ProfilSayfasi(k, new ProfilBilgiViewModel { AdSoyad = k.FullName }));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ProfilGuncelle([Bind(Prefix = "Bilgi")] ProfilBilgiViewModel model)
    {
        var k = await _userManager.GetUserAsync(User);
        if (k is null) return NotFound();
        if (!ModelState.IsValid) return View(nameof(Profil), await ProfilSayfasi(k, model));

        k.FullName = model.AdSoyad.Trim();
        await _userManager.UpdateAsync(k);

        // Üst menüdeki ad cookie'deki claim'den okunur; cookie yenilenir
        await _signInManager.RefreshSignInAsync(k);

        TempData["Basari"] = "Bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir([Bind(Prefix = "Sifre")] SifreDegistirViewModel model)
    {
        var k = await _userManager.GetUserAsync(User);
        if (k is null) return NotFound();

        if (ModelState.IsValid)
        {
            // Mevcut şifreyi doğrular, yeni şifreyi kurallara göre kontrol edip hash'ler
            var sonuc = await _userManager.ChangePasswordAsync(k, model.MevcutSifre, model.YeniSifre);
            if (sonuc.Succeeded)
            {
                // Şifre değişince SecurityStamp da değişir; bu oturum açık kalsın diye cookie yenilenir,
                // başka cihazlardaki eski oturumlar ise kapanır.
                await _signInManager.RefreshSignInAsync(k);
                TempData["Basari"] = "Şifreniz değiştirildi. Bir sonraki girişte yeni şifrenizi kullanın.";
                return RedirectToAction(nameof(Profil));
            }
            foreach (var hata in sonuc.Errors)
            {
                var alan = hata.Code == nameof(IdentityErrorDescriber.PasswordMismatch) ? "Sifre.MevcutSifre" : "Sifre.YeniSifre";
                ModelState.AddModelError(alan, hata.Description);
            }
        }

        return View(nameof(Profil), await ProfilSayfasi(k, new ProfilBilgiViewModel { AdSoyad = k.FullName }));
    }

    private async Task<ProfilSayfaViewModel> ProfilSayfasi(AppUser k, ProfilBilgiViewModel bilgi)
    {
        var roller = await _userManager.GetRolesAsync(k);
        return new ProfilSayfaViewModel
        {
            Bilgi = bilgi,
            Email = k.Email ?? "",
            RolAdi = roller.Contains(nameof(Role.Admin)) ? "Yönetici"
                   : roller.Contains(nameof(Role.Teacher)) ? "Öğretmen"
                   : roller.Contains(nameof(Role.Student)) ? "Öğrenci"
                   : string.Join(", ", roller), // rol yönetiminden eklenen özel roller adıyla gösterilir
            OgrenciNo = k.StudentNumber,
            KayitTarihi = k.CreatedAt
        };
    }

    public IActionResult AccessDenied() => View();

    private async Task SiniflariDoldur() =>
        ViewBag.Siniflar = await _uow.Classrooms.Query().OrderBy(s => s.Name)
            .Select(s => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(s.Name, s.Id.ToString()))
            .ToListAsync();

    private async Task<IActionResult> KayitFormu(RegisterViewModel model)
    {
        await SiniflariDoldur();
        return View(nameof(Register), model);
    }

    /// <summary>Identity'nin döndürdüğü hataları forma ekler (e-posta hatası e-posta alanına).</summary>
    private void HatalariEkle(IdentityResult sonuc, string varsayilanAlan)
    {
        foreach (var hata in sonuc.Errors)
        {
            var alan = hata.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)
                           or nameof(IdentityErrorDescriber.InvalidEmail)
                ? nameof(RegisterViewModel.Email)
                : varsayilanAlan;
            ModelState.AddModelError(alan, hata.Description);
        }
    }

    private IActionResult YonlendirRoleGore(ClaimsPrincipal user)
    {
        if (user.YetkisiVar(Yetkiler.PanelGiris))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        return RedirectToAction("Index", "Home");
    }
}
