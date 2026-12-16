using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;

namespace OdevPortali.Areas.Admin.Controllers;

/// <summary>
/// Rol ve yetki yönetimi. Roller Identity'nin RoleManager sınıfıyla AspNetRoles tablosunda,
/// rollerin yetkileri AspNetRoleClaims tablosunda ("Yetki" claim'i) tutulur.
/// Bir rolün yetkileri değişince o roldeki kullanıcıların cookie'si en geç 1 dakikada yenilenir
/// (SecurityStampValidator her kontrolde claim'leri veritabanından yeniden üretir).
/// </summary>
[Authorize(Policy = Yetkiler.RolYonet)]
public class RolController : AdminBaseController
{
    private static readonly string[] SistemRolleri = { nameof(Role.Admin), nameof(Role.Teacher), nameof(Role.Student) };

    private readonly RoleManager<AppRole> _roleManager;

    public RolController(RoleManager<AppRole> roleManager) => _roleManager = roleManager;

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Roller ve yetkiler";
        var roller = await _roleManager.Roles
            .OrderBy(r => r.Id)
            .Select(r => new { Rol = r, KullaniciSayisi = r.UserRoles.Count })
            .ToListAsync();

        var model = new List<RolListeItem>();
        foreach (var x in roller)
        {
            model.Add(new RolListeItem
            {
                Id = x.Rol.Id,
                Ad = x.Rol.Name!,
                Aciklama = x.Rol.Description,
                KullaniciSayisi = x.KullaniciSayisi,
                Yetkiler = await YetkileriGetirAsync(x.Rol),
                SistemRolu = SistemRoluMu(x.Rol.Name),
                TumYetkiler = x.Rol.Name == nameof(Role.Admin)
            });
        }
        return View(model);
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Yeni Rol";
        return View("Form", new RolFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RolFormViewModel model)
    {
        model.Ad = model.Ad?.Trim() ?? "";
        if (ModelState.IsValid && await _roleManager.RoleExistsAsync(model.Ad))
            ModelState.AddModelError(nameof(model.Ad), "Bu adda bir rol zaten var.");
        if (!ModelState.IsValid) return FormaDon(model, "Yeni Rol");

        var rol = new AppRole(model.Ad) { Description = Bosluk(model.Aciklama) };
        var sonuc = await _roleManager.CreateAsync(rol);
        if (sonuc.Succeeded)
            sonuc = await YetkileriKaydetAsync(rol, model.SeciliYetkiler);
        if (!sonuc.Succeeded)
        {
            foreach (var h in sonuc.Errors) ModelState.AddModelError(string.Empty, h.Description);
            return FormaDon(model, "Yeni Rol");
        }

        Basari($"'{rol.Name}' rolü oluşturuldu. Kullanıcılar sayfasından bu rolü kullanıcılara verebilirsiniz.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var rol = await _roleManager.FindByIdAsync(id.ToString());
        if (rol is null) return NotFound();
        return FormaDon(new RolFormViewModel
        {
            Id = rol.Id,
            Ad = rol.Name!,
            Aciklama = rol.Description,
            SeciliYetkiler = await YetkileriGetirAsync(rol)
        }, $"Rolü Düzenle: {rol.Name}");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RolFormViewModel model)
    {
        var rol = await _roleManager.FindByIdAsync(id.ToString());
        if (rol is null) return NotFound();

        model.Id = id;
        var sistem = SistemRoluMu(rol.Name);
        // Sistem rollerinin adı değişmez: kodda politikalar ve öğrenci sayfaları bu adlara bağlıdır
        model.Ad = sistem ? rol.Name! : model.Ad?.Trim() ?? "";
        if (!sistem && ModelState.IsValid && !string.Equals(model.Ad, rol.Name, StringComparison.OrdinalIgnoreCase)
            && await _roleManager.RoleExistsAsync(model.Ad))
            ModelState.AddModelError(nameof(model.Ad), "Bu adda bir rol zaten var.");
        if (!ModelState.IsValid) return FormaDon(model, $"Rolü Düzenle: {rol.Name}");

        rol.Name = model.Ad;
        rol.Description = Bosluk(model.Aciklama);
        var sonuc = await _roleManager.UpdateAsync(rol);
        // Admin her yetkiye zaten sahip; onun yetki kayıtlarına dokunulmaz
        if (sonuc.Succeeded && rol.Name != nameof(Role.Admin))
            sonuc = await YetkileriKaydetAsync(rol, model.SeciliYetkiler);
        if (!sonuc.Succeeded)
        {
            foreach (var h in sonuc.Errors) ModelState.AddModelError(string.Empty, h.Description);
            return FormaDon(model, $"Rolü Düzenle: {rol.Name}");
        }

        Basari($"'{rol.Name}' rolü güncellendi. Bu roldeki kullanıcıların yetkileri en geç 1 dakika içinde yenilenir.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var rol = await _roleManager.Roles.Include(r => r.UserRoles).FirstOrDefaultAsync(r => r.Id == id);
        if (rol is null) return NotFound();

        if (SistemRoluMu(rol.Name))
            Hata("Sistem rolleri (Admin, Teacher, Student) silinemez.");
        else if (rol.UserRoles.Count > 0)
            Hata($"'{rol.Name}' rolünde {rol.UserRoles.Count} kullanıcı var. Önce bu kullanıcıların rolünü değiştirin.");
        else
        {
            // Rol silinince AspNetRoleClaims'teki yetkileri de cascade ile silinir
            await _roleManager.DeleteAsync(rol);
            Basari($"'{rol.Name}' rolü silindi.");
        }
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------

    private static bool SistemRoluMu(string? ad) => SistemRolleri.Contains(ad);

    private static string? Bosluk(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private IActionResult FormaDon(RolFormViewModel model, string baslik)
    {
        ViewData["Title"] = baslik;
        var mevcutAd = model.Id == 0 ? null : _roleManager.Roles.Where(r => r.Id == model.Id).Select(r => r.Name).FirstOrDefault();
        model.SistemRolu = SistemRoluMu(mevcutAd);
        model.TumYetkiler = mevcutAd == nameof(Role.Admin);
        return View("Form", model);
    }

    private async Task<List<string>> YetkileriGetirAsync(AppRole rol) =>
        (await _roleManager.GetClaimsAsync(rol))
            .Where(c => c.Type == Yetkiler.ClaimTuru)
            .Select(c => c.Value)
            .ToList();

    /// <summary>Rolün yetkilerini formdaki seçimle eşitler: işareti kaldırılanlar silinir, yeni işaretlenenler eklenir.</summary>
    private async Task<IdentityResult> YetkileriKaydetAsync(AppRole rol, IEnumerable<string> secilenler)
    {
        var gecerli = Yetkiler.Tumu.Select(y => y.Kod).ToHashSet();
        var istenen = secilenler.Where(gecerli.Contains).ToHashSet();
        var mevcut = (await _roleManager.GetClaimsAsync(rol)).Where(c => c.Type == Yetkiler.ClaimTuru).ToList();

        foreach (var claim in mevcut.Where(c => !istenen.Contains(c.Value)))
        {
            var sonuc = await _roleManager.RemoveClaimAsync(rol, claim);
            if (!sonuc.Succeeded) return sonuc;
        }
        foreach (var kod in istenen.Where(k => mevcut.All(c => c.Value != k)))
        {
            var sonuc = await _roleManager.AddClaimAsync(rol, new Claim(Yetkiler.ClaimTuru, kod));
            if (!sonuc.Succeeded) return sonuc;
        }
        return IdentityResult.Success;
    }
}
