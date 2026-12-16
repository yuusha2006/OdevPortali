using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Areas.Admin.Controllers;

/// <summary>
/// Kullanıcı yönetimi "Kullanici.Yonet" yetkisi isteyen sayfalardır. Kullanıcı ekleme, şifre ve rol
/// işlemleri Identity'nin UserManager sınıfıyla yapılır; roller AspNetRoles tablosundan listelenir.
/// </summary>
[Authorize(Policy = Yetkiler.KullaniciYonet)]
public class KullaniciController : AdminBaseController
{
    private readonly IUnitOfWork _uow;
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<AppRole> _roleManager;

    public KullaniciController(IUnitOfWork uow, UserManager<AppUser> userManager, RoleManager<AppRole> roleManager)
    {
        _uow = uow;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    private const int SayfaBoyutu = 10;

    public async Task<IActionResult> Index(string? q, string? rol, int sayfa = 1)
    {
        ViewData["Title"] = "Kullanıcılar";
        ViewBag.Q = q;
        ViewBag.Rol = rol;
        ViewBag.Roller = await RolListesiAsync(rol);
        return View(await Ara(q, rol, sayfa));
    }

    /// <summary>AJAX: canlı arama ve sayfa geçişi; yalnızca tablo + sayfalama partial'ını döner.</summary>
    [HttpGet]
    public async Task<IActionResult> Liste(string? q, string? rol, int sayfa = 1) =>
        PartialView("_KullaniciListesi", await Ara(q, rol, sayfa));

    /// <summary>AJAX: aktif/pasif durumunu değiştirir.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AktiflikDegistir([FromBody] AktiflikViewModel model)
    {
        if (model is null) // gövde geçerli JSON değilse model bağlanamaz
            return BadRequest(new { basarili = false, mesaj = "Geçersiz istek." });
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

    public async Task<IActionResult> Create()
    {
        ViewData["Title"] = "Yeni Kullanıcı";
        var model = new KullaniciFormViewModel();
        model.Roller = await RolListesiAsync(model.Rol);
        model.Siniflar = await SinifListesiAsync();
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(KullaniciFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Yeni kullanıcı için şifre zorunludur.");
        await Dogrula(model);
        if (!ModelState.IsValid) return await FormaDon(model, "Yeni Kullanıcı");

        var k = new AppUser();
        Aktar(model, k);
        // CreateAsync şifreyi hash'ler; ardından kullanıcı seçilen role eklenir (AspNetUserRoles)
        var sonuc = await _userManager.CreateAsync(k, model.Sifre!);
        if (sonuc.Succeeded)
            sonuc = await _userManager.AddToRoleAsync(k, model.Rol);
        if (!sonuc.Succeeded)
        {
            HatalariEkle(sonuc);
            return await FormaDon(model, "Yeni Kullanıcı");
        }
        Basari("Kullanıcı oluşturuldu.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var k = await _userManager.FindByIdAsync(id.ToString());
        if (k is null) return NotFound();
        var model = new KullaniciFormViewModel
        {
            Id = k.Id, AdSoyad = k.FullName, Email = k.Email ?? "", Rol = await AnaRolAsync(k),
            OgrenciNo = k.StudentNumber, AktifMi = k.IsActive, SinifId = k.ClassroomId
        };
        return await FormaDon(model, "Kullanıcıyı Düzenle");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, KullaniciFormViewModel model)
    {
        var k = await _userManager.FindByIdAsync(id.ToString());
        if (k is null) return NotFound();

        model.Id = id;
        var eskiRol = await AnaRolAsync(k);
        if (id == AktifKullaniciId && (model.Rol != eskiRol || !model.AktifMi))
            ModelState.AddModelError(string.Empty, "Kendi rolünüzü değiştiremez veya hesabınızı pasif yapamazsınız.");
        await Dogrula(model);
        if (!ModelState.IsValid) return await FormaDon(model, "Kullanıcıyı Düzenle");

        var pasiflesti = k.IsActive && !model.AktifMi;
        Aktar(model, k);
        var sonuc = await _userManager.UpdateAsync(k);

        // Rol değiştiyse AspNetUserRoles güncellenir
        if (sonuc.Succeeded && eskiRol != model.Rol)
        {
            sonuc = await _userManager.RemoveFromRolesAsync(k, await _userManager.GetRolesAsync(k));
            if (sonuc.Succeeded) sonuc = await _userManager.AddToRoleAsync(k, model.Rol);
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
            return await FormaDon(model, "Kullanıcıyı Düzenle");
        }
        // Pasifleştirilen kullanıcının açık oturumu SecurityStamp değişince kapanır.
        // Rol değişikliği ise oturumu kapatmadan, claim'ler 1 dakikada bir yenilendiği için kendiliğinden yansır.
        if (pasiflesti) await _userManager.UpdateSecurityStampAsync(k);

        Basari("Kullanıcı güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------

    /// <summary>Filtreyi uygular ve generic repository'nin GetPagedAsync metoduyla tek sayfa getirir.</summary>
    private Task<PagedList<AppUser>> Ara(string? q, string? rol, int sayfa)
    {
        q = q?.Trim();
        return _uow.Users.GetPagedAsync(sayfa, SayfaBoyutu, sorgu =>
        {
            if (!string.IsNullOrEmpty(rol))
                sorgu = sorgu.Where(k => k.UserRoles.Any(ur => ur.Role.Name == rol));
            if (!string.IsNullOrEmpty(q))
                sorgu = sorgu.Where(k => k.FullName.Contains(q) || k.Email!.Contains(q) || (k.StudentNumber != null && k.StudentNumber.Contains(q)));
            // Rol Id'leri: 1 Admin, 2 Teacher, 3 Student, sonrakiler özel roller; önce yöneticiler listelenir
            return sorgu
                .Include(k => k.UserRoles).ThenInclude(ur => ur.Role)
                .Include(k => k.Classroom)
                .OrderBy(k => k.UserRoles.Min(ur => (int?)ur.RoleId) ?? int.MaxValue)
                .ThenBy(k => k.FullName).ThenBy(k => k.Id);
        });
    }

    /// <summary>Rol seçim kutusu: AspNetRoles tablosundaki bütün roller (Türkçe açıklamasıyla).</summary>
    private async Task<List<SelectListItem>> RolListesiAsync(string? secili) =>
        (await _roleManager.Roles.OrderBy(r => r.Id).ToListAsync())
            .Select(r => new SelectListItem(RolGorunenAd(r), r.Name, r.Name == secili))
            .ToList();

    private async Task<List<SelectListItem>> SinifListesiAsync() =>
        await _uow.Classrooms.Query().OrderBy(s => s.Name)
            .Select(s => new SelectListItem(s.Name, s.Id.ToString()))
            .ToListAsync();

    public static string RolGorunenAd(AppRole r) => r.Name switch
    {
        nameof(Role.Admin) => "Admin",
        nameof(Role.Teacher) => "Öğretmen",
        nameof(Role.Student) => "Öğrenci",
        _ => r.Name ?? ""
    };

    private async Task<IActionResult> FormaDon(KullaniciFormViewModel model, string baslik)
    {
        ViewData["Title"] = baslik;
        model.Roller = await RolListesiAsync(model.Rol);
        model.Siniflar = await SinifListesiAsync();
        return View("Form", model);
    }

    /// <summary>Kullanıcının rolü (birden fazlaysa en düşük Id'li, yani en yetkili sistem rolü).</summary>
    private async Task<string> AnaRolAsync(AppUser k) =>
        await _uow.Users.Query().Where(u => u.Id == k.Id)
            .SelectMany(u => u.UserRoles).OrderBy(ur => ur.RoleId).Select(ur => ur.Role.Name!)
            .FirstOrDefaultAsync() ?? nameof(Role.Student);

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
        if (!await _roleManager.RoleExistsAsync(model.Rol))
            ModelState.AddModelError(nameof(model.Rol), "Geçerli bir rol seçiniz.");

        var email = model.Email?.Trim().ToUpperInvariant();
        if (email is not null && await _uow.Users.AnyAsync(k => k.NormalizedEmail == email && k.Id != model.Id))
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta başka bir kullanıcıda kayıtlı.");

        if (model.Rol == nameof(Role.Student))
        {
            if (string.IsNullOrWhiteSpace(model.OgrenciNo))
                ModelState.AddModelError(nameof(model.OgrenciNo), "Öğrenci için öğrenci numarası zorunludur.");
            else if (await _uow.Users.AnyAsync(k => k.StudentNumber == model.OgrenciNo.Trim() && k.Id != model.Id))
                ModelState.AddModelError(nameof(model.OgrenciNo), "Bu öğrenci numarası başka bir kullanıcıda kayıtlı.");

            if (model.SinifId is null || !await _uow.Classrooms.AnyAsync(s => s.Id == model.SinifId))
                ModelState.AddModelError(nameof(model.SinifId), "Öğrencinin sınıfını seçiniz.");
        }
    }

    private static void Aktar(KullaniciFormViewModel m, AppUser k)
    {
        k.FullName = m.AdSoyad.Trim();
        k.Email = m.Email.Trim().ToLowerInvariant();
        k.UserName = k.Email; // kullanıcı adı = e-posta (UserManager normalize alanları kendisi doldurur)
        k.StudentNumber = m.Rol == nameof(Role.Student) ? m.OgrenciNo?.Trim() : null;
        k.ClassroomId = m.Rol == nameof(Role.Student) ? m.SinifId : null; // yalnızca öğrencinin sınıfı olur
        k.IsActive = m.AktifMi;
    }
}
