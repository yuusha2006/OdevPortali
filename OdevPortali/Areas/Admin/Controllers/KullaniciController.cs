using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Areas.Admin.Controllers;

/// <summary>Kullanıcı yönetimi yalnızca Admin rolüne açıktır.</summary>
[Authorize(Policy = "AdminPolicy")]
public class KullaniciController : AdminBaseController
{
    private readonly IUnitOfWork _uow;
    private readonly UserManager<AppUser> _userManager;

    public KullaniciController(IUnitOfWork uow, UserManager<AppUser> userManager)
    {
        _uow = uow;
        _userManager = userManager;
    }

    private const int SayfaBoyutu = 10;

    public async Task<IActionResult> Index(string? q, Role? rol, int sayfa = 1)
    {
        ViewData["Title"] = "Kullanıcılar";
        ViewBag.Q = q;
        ViewBag.Rol = rol;
        return View(await Ara(q, rol, sayfa));
    }

    /// <summary>AJAX: canlı arama ve sayfa geçişi; yalnızca tablo + sayfalama partial'ını döner.</summary>
    [HttpGet]
    public async Task<IActionResult> Liste(string? q, Role? rol, int sayfa = 1) =>
        PartialView("_KullaniciListesi", await Ara(q, rol, sayfa));

    /// <summary>AJAX: aktif/pasif durumunu değiştirir.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AktiflikDegistir([FromBody] AktiflikViewModel model)
    {
        var k = await _userManager.FindByIdAsync(model.Id.ToString());
        if (k is null) return NotFound(new { basarili = false, mesaj = "Kullanıcı bulunamadı." });
        if (k.Id == AktifKullaniciId)
            return BadRequest(new { basarili = false, mesaj = "Kendi hesabınızı pasif yapamazsınız." });

        k.IsActive = !k.IsActive;
        await _userManager.UpdateAsync(k);
        // SecurityStamp değişince kullanıcının açık oturumu en geç 1 dakika içinde kapanır
        if (!k.IsActive) await _userManager.UpdateSecurityStampAsync(k);
        return Json(new { basarili = true, aktif = k.IsActive, mesaj = $"{k.FullName} {(k.IsActive ? "aktif" : "pasif")} yapıldı." });
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Yeni Kullanıcı";
        return View("Form", new KullaniciFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(KullaniciFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Yeni kullanıcı için şifre zorunludur.");
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Yeni Kullanıcı";
            return View("Form", model);
        }

        var k = new AppUser();
        Aktar(model, k);
        var sonuc = await _userManager.CreateAsync(k, model.Sifre!);
        if (sonuc.Succeeded)
            sonuc = await _userManager.AddToRoleAsync(k, model.Rol.ToString());
        if (!sonuc.Succeeded)
        {
            HatalariEkle(sonuc);
            ViewData["Title"] = "Yeni Kullanıcı";
            return View("Form", model);
        }
        Basari("Kullanıcı oluşturuldu.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var k = await _userManager.FindByIdAsync(id.ToString());
        if (k is null) return NotFound();
        ViewData["Title"] = "Kullanıcıyı Düzenle";
        return View("Form", new KullaniciFormViewModel
        {
            Id = k.Id, AdSoyad = k.FullName, Email = k.Email ?? "", Rol = await AnaRolAsync(k),
            OgrenciNo = k.StudentNumber, AktifMi = k.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, KullaniciFormViewModel model)
    {
        var k = await _userManager.FindByIdAsync(id.ToString());
        if (k is null) return NotFound();

        model.Id = id;
        if (id == AktifKullaniciId && (model.Rol != Role.Admin || !model.AktifMi))
            ModelState.AddModelError(string.Empty, "Kendi rolünüzü değiştiremez veya hesabınızı pasif yapamazsınız.");
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Kullanıcıyı Düzenle";
            return View("Form", model);
        }

        var eskiRol = await AnaRolAsync(k);
        var pasiflesti = k.IsActive && !model.AktifMi;
        Aktar(model, k);
        var sonuc = await _userManager.UpdateAsync(k);

        // Rol değiştiyse AspNetUserRoles güncellenir
        if (sonuc.Succeeded && eskiRol != model.Rol)
        {
            sonuc = await _userManager.RemoveFromRolesAsync(k, await _userManager.GetRolesAsync(k));
            if (sonuc.Succeeded) sonuc = await _userManager.AddToRoleAsync(k, model.Rol.ToString());
        }
        // Yeni şifre girildiyse eskisi kaldırılıp yenisi hash'lenerek eklenir
        if (sonuc.Succeeded && !string.IsNullOrWhiteSpace(model.Sifre))
        {
            sonuc = await _userManager.RemovePasswordAsync(k);
            if (sonuc.Succeeded) sonuc = await _userManager.AddPasswordAsync(k, model.Sifre);
        }
        if (!sonuc.Succeeded)
        {
            HatalariEkle(sonuc);
            ViewData["Title"] = "Kullanıcıyı Düzenle";
            return View("Form", model);
        }
        // Rol değişikliği, pasifleştirme veya şifre değişikliği açık oturumlara yansısın
        if (pasiflesti || eskiRol != model.Rol) await _userManager.UpdateSecurityStampAsync(k);

        Basari("Kullanıcı güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------

    /// <summary>Filtreyi uygular ve generic repository'nin GetPagedAsync metoduyla tek sayfa getirir.</summary>
    private Task<PagedList<AppUser>> Ara(string? q, Role? rol, int sayfa)
    {
        q = q?.Trim();
        return _uow.Users.GetPagedAsync(sayfa, SayfaBoyutu, sorgu =>
        {
            if (rol.HasValue)
            {
                var rolAdi = rol.Value.ToString();
                sorgu = sorgu.Where(k => k.UserRoles.Any(ur => ur.Role.Name == rolAdi));
            }
            if (!string.IsNullOrEmpty(q))
                sorgu = sorgu.Where(k => k.FullName.Contains(q) || k.Email!.Contains(q) || (k.StudentNumber != null && k.StudentNumber.Contains(q)));
            // Rol Id'leri: 1 Admin, 2 Teacher, 3 Student; önce yöneticiler, sonra öğretmenler listelenir
            return sorgu
                .Include(k => k.UserRoles).ThenInclude(ur => ur.Role)
                .OrderBy(k => k.UserRoles.Min(ur => (int?)ur.RoleId) ?? int.MaxValue)
                .ThenBy(k => k.FullName).ThenBy(k => k.Id);
        });
    }

    /// <summary>Kullanıcının sistem rolü (birden fazlaysa en yetkilisi).</summary>
    private async Task<Role> AnaRolAsync(AppUser k)
    {
        var roller = await _userManager.GetRolesAsync(k);
        return roller.Contains(nameof(Role.Admin)) ? Role.Admin
             : roller.Contains(nameof(Role.Teacher)) ? Role.Teacher : Role.Student;
    }

    private void HatalariEkle(IdentityResult sonuc)
    {
        foreach (var hata in sonuc.Errors)
        {
            var alan = hata.Code.StartsWith("Password") ? nameof(KullaniciFormViewModel.Sifre)
                     : hata.Code.Contains("Email") || hata.Code.Contains("UserName") ? nameof(KullaniciFormViewModel.Email)
                     : string.Empty;
            ModelState.AddModelError(alan, hata.Description);
        }
    }

    private async Task Dogrula(KullaniciFormViewModel model)
    {
        var email = model.Email?.Trim().ToUpperInvariant();
        if (email is not null && await _uow.Users.AnyAsync(k => k.NormalizedEmail == email && k.Id != model.Id))
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta başka bir kullanıcıda kayıtlı.");

        if (model.Rol == Role.Student)
        {
            if (string.IsNullOrWhiteSpace(model.OgrenciNo))
                ModelState.AddModelError(nameof(model.OgrenciNo), "Öğrenci için öğrenci numarası zorunludur.");
            else if (await _uow.Users.AnyAsync(k => k.StudentNumber == model.OgrenciNo.Trim() && k.Id != model.Id))
                ModelState.AddModelError(nameof(model.OgrenciNo), "Bu öğrenci numarası başka bir kullanıcıda kayıtlı.");
        }
    }

    private static void Aktar(KullaniciFormViewModel m, AppUser k)
    {
        k.FullName = m.AdSoyad.Trim();
        k.Email = m.Email.Trim().ToLowerInvariant();
        k.UserName = k.Email; // kullanıcı adı = e-posta (UserManager normalize alanları kendisi doldurur)
        k.StudentNumber = m.Rol == Role.Student ? m.OgrenciNo?.Trim() : null;
        k.IsActive = m.AktifMi;
    }
}
