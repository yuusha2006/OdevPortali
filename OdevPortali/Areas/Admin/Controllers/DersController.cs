using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Areas.Admin.Controllers;

[Authorize(Policy = Yetkiler.DersYonet)]
public class DersController : AdminBaseController
{
    private readonly IUnitOfWork _uow;

    public DersController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        var dersler = await _uow.Courses.Query()
            .Where(d => TumDerslereErisim || d.TeacherId == AktifKullaniciId)
            .Include(d => d.Teacher)
            .Include(d => d.Enrollments)
            .Include(d => d.Assignments)
            .OrderBy(d => d.Code)
            .ToListAsync();
        ViewData["Title"] = "Dersler";
        return View(dersler);
    }

    public async Task<IActionResult> Create()
    {
        var model = new DersFormViewModel { OgretmenId = AktifKullaniciId };
        await OgretmenListesiDoldur(model);
        ViewData["Title"] = "Yeni Ders";
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DersFormViewModel model)
    {
        if (!TumDerslereErisim) model.OgretmenId = AktifKullaniciId;
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            await OgretmenListesiDoldur(model);
            ViewData["Title"] = "Yeni Ders";
            return View("Form", model);
        }

        await _uow.Courses.AddAsync(new Course
        {
            Code = model.Kod.Trim().ToUpperInvariant(),
            Name = model.Ad.Trim(),
            Description = model.Aciklama,
            IsActive = model.AktifMi,
            TeacherId = model.OgretmenId
        });
        await _uow.SaveAsync();
        Basari("Ders oluşturuldu.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var ders = await _uow.Courses.GetByIdAsync(id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        var model = new DersFormViewModel
        {
            Id = ders.Id, Kod = ders.Code, Ad = ders.Name, Aciklama = ders.Description,
            AktifMi = ders.IsActive, OgretmenId = ders.TeacherId
        };
        await OgretmenListesiDoldur(model);
        ViewData["Title"] = "Dersi Düzenle";
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DersFormViewModel model)
    {
        var ders = await _uow.Courses.GetByIdAsync(id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        model.Id = id;
        if (!TumDerslereErisim) model.OgretmenId = ders.TeacherId;
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            await OgretmenListesiDoldur(model);
            ViewData["Title"] = "Dersi Düzenle";
            return View("Form", model);
        }

        ders.Code = model.Kod.Trim().ToUpperInvariant();
        ders.Name = model.Ad.Trim();
        ders.Description = model.Aciklama;
        ders.IsActive = model.AktifMi;
        ders.TeacherId = model.OgretmenId;
        await _uow.SaveAsync();
        Basari("Ders güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var ders = await _uow.Courses.GetByIdAsync(id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        if (await _uow.Assignments.AnyAsync(o => o.CourseId == id))
        {
            Hata("Bu derse ait ödevler var. Önce ödevleri silin veya dersi pasif yapın.");
            return RedirectToAction(nameof(Index));
        }

        _uow.Courses.Remove(ders);
        await _uow.SaveAsync();
        Basari("Ders silindi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Öğrenci kayıtları ----------

    public async Task<IActionResult> Ogrenciler(int id)
    {
        var ders = await _uow.Courses.Query()
            .Include(d => d.Enrollments).ThenInclude(k => k.Student)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        var kayitliIdler = ders.Enrollments.Select(k => k.StudentId).ToList();
        var eklenebilir = await _uow.Users.QueryInRole(Role.Student)
            .Where(k => k.IsActive && !kayitliIdler.Contains(k.Id))
            .OrderBy(k => k.FullName)
            .Select(k => new SelectListItem($"{k.FullName} ({k.StudentNumber})", k.Id.ToString()))
            .ToListAsync();

        var model = new DersOgrencileriViewModel
        {
            DersId = ders.Id,
            DersAdi = ders.Name,
            DersKodu = ders.Code,
            Kayitlilar = ders.Enrollments
                .OrderBy(k => k.Student.FullName)
                .Select(k => (k.Id, k.StudentId, k.Student.FullName, k.Student.StudentNumber, k.Student.Email ?? "", k.CreatedAt))
                .ToList(),
            EklenebilirOgrenciler = eklenebilir
        };
        ViewData["Title"] = $"{ders.Code} - Kayıtlı Öğrenciler";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> OgrenciEkle(int dersId, int ogrenciId)
    {
        var ders = await _uow.Courses.GetByIdAsync(dersId);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        var ogrenciVar = await _uow.Users.IsInRoleAsync(ogrenciId, Role.Student);
        var zatenKayitli = await _uow.Enrollments.AnyAsync(k => k.CourseId == dersId && k.StudentId == ogrenciId);
        if (ogrenciVar && !zatenKayitli)
        {
            await _uow.Enrollments.AddAsync(new Enrollment { CourseId = dersId, StudentId = ogrenciId });
            await _uow.SaveAsync();
            Basari("Öğrenci derse eklendi.");
        }
        return RedirectToAction(nameof(Ogrenciler), new { id = dersId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> OgrenciCikar(int kayitId)
    {
        var kayit = await _uow.Enrollments.Query().Include(k => k.Course)
            .FirstOrDefaultAsync(k => k.Id == kayitId);
        if (kayit is null) return NotFound();
        if (!YetkiliMi(kayit.Course)) return Forbid();

        _uow.Enrollments.Remove(kayit);
        await _uow.SaveAsync();
        Basari("Öğrenci dersten çıkarıldı.");
        return RedirectToAction(nameof(Ogrenciler), new { id = kayit.CourseId });
    }

    // ---------- Yardımcılar ----------

    private bool YetkiliMi(Course ders) => TumDerslereErisim || ders.TeacherId == AktifKullaniciId;

    private async Task Dogrula(DersFormViewModel model)
    {
        var kod = model.Kod?.Trim().ToUpperInvariant();
        if (kod is not null && await _uow.Courses.AnyAsync(d => d.Code == kod && d.Id != model.Id))
            ModelState.AddModelError(nameof(model.Kod), "Bu ders kodu zaten kullanılıyor.");

        if (!await _uow.Users.IsInRoleAsync(model.OgretmenId, Role.Teacher))
            ModelState.AddModelError(nameof(model.OgretmenId), "Geçerli bir öğretmen seçiniz.");
    }

    private async Task OgretmenListesiDoldur(DersFormViewModel model)
    {
        model.Ogretmenler = await _uow.Users.QueryInRole(Role.Teacher)
            .Where(k => k.IsActive)
            .OrderBy(k => k.FullName)
            .Select(k => new SelectListItem(k.FullName, k.Id.ToString()))
            .ToListAsync();
    }
}
