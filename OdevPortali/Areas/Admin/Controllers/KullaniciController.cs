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
    private readonly IPasswordHasher<AppUser> _hasher;

    public KullaniciController(IUnitOfWork uow, IPasswordHasher<AppUser> hasher)
    {
        _uow = uow;
        _hasher = hasher;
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
        var k = await _uow.Users.GetByIdAsync(model.Id);
        if (k is null) return NotFound(new { basarili = false, mesaj = "Kullanıcı bulunamadı." });
        if (k.Id == AktifKullaniciId)
            return BadRequest(new { basarili = false, mesaj = "Kendi hesabınızı pasif yapamazsınız." });

        k.IsActive = !k.IsActive;
        await _uow.SaveAsync();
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
        k.PasswordHash = _hasher.HashPassword(k, model.Sifre!);
        await _uow.Users.AddAsync(k);
        await _uow.SaveAsync();
        Basari("Kullanıcı oluşturuldu.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var k = await _uow.Users.GetByIdAsync(id);
        if (k is null) return NotFound();
        ViewData["Title"] = "Kullanıcıyı Düzenle";
        return View("Form", new KullaniciFormViewModel
        {
            Id = k.Id, AdSoyad = k.FullName, Email = k.Email, Rol = k.Role, OgrenciNo = k.StudentNumber, AktifMi = k.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, KullaniciFormViewModel model)
    {
        var k = await _uow.Users.GetByIdAsync(id);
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

        Aktar(model, k);
        if (!string.IsNullOrWhiteSpace(model.Sifre))
            k.PasswordHash = _hasher.HashPassword(k, model.Sifre);
        await _uow.SaveAsync();
        Basari("Kullanıcı güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------

    /// <summary>Filtreyi uygular ve generic repository'nin SayfalaAsync metoduyla tek sayfa getirir.</summary>
    private Task<PagedList<AppUser>> Ara(string? q, Role? rol, int sayfa)
    {
        q = q?.Trim();
        return _uow.Users.GetPagedAsync(sayfa, SayfaBoyutu, sorgu =>
        {
            if (rol.HasValue) sorgu = sorgu.Where(k => k.Role == rol);
            if (!string.IsNullOrEmpty(q))
                sorgu = sorgu.Where(k => k.FullName.Contains(q) || k.Email.Contains(q) || (k.StudentNumber != null && k.StudentNumber.Contains(q)));
            return sorgu.OrderBy(k => k.Role).ThenBy(k => k.FullName).ThenBy(k => k.Id);
        });
    }

    private async Task Dogrula(KullaniciFormViewModel model)
    {
        var email = model.Email?.Trim().ToLowerInvariant();
        if (email is not null && await _uow.Users.AnyAsync(k => k.Email == email && k.Id != model.Id))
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
        k.Role = m.Rol;
        k.StudentNumber = m.Rol == Role.Student ? m.OgrenciNo?.Trim() : null;
        k.IsActive = m.AktifMi;
    }
}
