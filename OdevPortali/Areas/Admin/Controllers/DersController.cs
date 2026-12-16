using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Areas.Admin.Controllers;

/// <summary>
/// Ders yönetimi. Bir ders bir veya birden fazla sınıfa açılır (DersSiniflari); o sınıflardaki öğrenciler
/// derse kendiliğinden kayıtlı sayılır. Öğrenciler sayfası sınıf sınıf gösterilir.
/// </summary>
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
            .Include(d => d.Classrooms).ThenInclude(cc => cc.Classroom).ThenInclude(s => s.Students)
            .Include(d => d.Assignments)
            .OrderBy(d => d.Code)
            .AsSplitQuery()
            .ToListAsync();
        ViewData["Title"] = "Dersler";
        return View(dersler);
    }

    public async Task<IActionResult> Create()
    {
        var model = new DersFormViewModel { OgretmenId = AktifKullaniciId };
        await ListeleriDoldur(model);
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
            await ListeleriDoldur(model);
            ViewData["Title"] = "Yeni Ders";
            return View("Form", model);
        }

        var ders = new Course
        {
            Code = model.Kod.Trim().ToUpperInvariant(),
            Name = model.Ad.Trim(),
            Description = model.Aciklama,
            IsActive = model.AktifMi,
            TeacherId = model.OgretmenId
        };
        // Dersin açıldığı sınıflar: DersSiniflari tablosuna satır olarak eklenir
        foreach (var sinifId in model.SinifIdleri.Distinct())
            ders.Classrooms.Add(new CourseClassroom { ClassroomId = sinifId });

        await _uow.Courses.AddAsync(ders);
        await _uow.SaveAsync();
        Basari("Ders oluşturuldu.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var ders = await _uow.Courses.Query().Include(d => d.Classrooms).FirstOrDefaultAsync(d => d.Id == id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        var model = new DersFormViewModel
        {
            Id = ders.Id, Kod = ders.Code, Ad = ders.Name, Aciklama = ders.Description,
            AktifMi = ders.IsActive, OgretmenId = ders.TeacherId,
            SinifIdleri = ders.Classrooms.Select(cc => cc.ClassroomId).ToList()
        };
        await ListeleriDoldur(model);
        ViewData["Title"] = "Dersi Düzenle";
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DersFormViewModel model)
    {
        var ders = await _uow.Courses.Query()
            .Include(d => d.Classrooms)
            .Include(d => d.Assignments).ThenInclude(o => o.Classrooms)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        model.Id = id;
        if (!TumDerslereErisim) model.OgretmenId = ders.TeacherId;
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            await ListeleriDoldur(model);
            ViewData["Title"] = "Dersi Düzenle";
            return View("Form", model);
        }

        ders.Code = model.Kod.Trim().ToUpperInvariant();
        ders.Name = model.Ad.Trim();
        ders.Description = model.Aciklama;
        ders.IsActive = model.AktifMi;
        ders.TeacherId = model.OgretmenId;

        // Sınıf listesini formdaki seçimle eşitle
        var secilen = model.SinifIdleri.ToHashSet();
        foreach (var cc in ders.Classrooms.Where(cc => !secilen.Contains(cc.ClassroomId)).ToList())
        {
            ders.Classrooms.Remove(cc);
            // Dersten çıkarılan sınıf, dersin ödevlerinden de çıkarılır
            foreach (var odev in ders.Assignments)
                foreach (var ac in odev.Classrooms.Where(ac => ac.ClassroomId == cc.ClassroomId).ToList())
                    odev.Classrooms.Remove(ac);
        }
        foreach (var sinifId in secilen.Where(s => ders.Classrooms.All(cc => cc.ClassroomId != s)))
            ders.Classrooms.Add(new CourseClassroom { ClassroomId = sinifId });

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

    // ---------- Dersin öğrencileri (sınıf sınıf) ----------

    /// <summary>
    /// Dersin öğrencileri. Öğretmen önce sınıf seçer ve yalnızca o sınıfın öğrencilerini görür;
    /// sınıf seçilmezse dersin ilk sınıfı açılır. Öğrenci eklemek/çıkarmak sınıf yönetiminden yapılır.
    /// </summary>
    public async Task<IActionResult> Ogrenciler(int id, int? sinifId)
    {
        var ders = await _uow.Courses.Query()
            .Include(d => d.Classrooms).ThenInclude(cc => cc.Classroom).ThenInclude(s => s.Students)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        var siniflar = ders.Classrooms.Select(cc => cc.Classroom).OrderBy(s => s.Name).ToList();
        var secili = siniflar.FirstOrDefault(s => s.Id == sinifId) ?? siniflar.FirstOrDefault();

        var model = new DersOgrencileriViewModel
        {
            DersId = ders.Id,
            DersAdi = ders.Name,
            DersKodu = ders.Code,
            Siniflar = siniflar.Select(s => (s.Id, s.Name, s.Students.Count)).ToList(),
            SeciliSinifId = secili?.Id
        };

        if (secili is not null)
        {
            // Seçili sınıfa verilmiş ödevler ve bu sınıftaki öğrencilerin o ödevlere teslimleri
            model.OdevSayisi = await _uow.Assignments.CountAsync(o => o.CourseId == id
                && o.Classrooms.Any(ac => ac.ClassroomId == secili.Id));
            model.Ogrenciler = (await _uow.Users.Query()
                .Where(u => u.ClassroomId == secili.Id)
                .OrderBy(u => u.FullName)
                .Select(u => new
                {
                    u.FullName,
                    u.StudentNumber,
                    u.Email,
                    Teslim = u.Submissions.Count(t => t.Assignment.CourseId == id)
                })
                .ToListAsync())
                .Select(x => (x.FullName, x.StudentNumber, x.Email ?? "", x.Teslim))
                .ToList();
        }

        ViewData["Title"] = $"{ders.Code} - Öğrenciler";
        return View(model);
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

        var gecerliSiniflar = await _uow.Classrooms.Query().Select(s => s.Id).ToListAsync();
        if (model.SinifIdleri.Any(s => !gecerliSiniflar.Contains(s)))
            ModelState.AddModelError(nameof(model.SinifIdleri), "Geçersiz sınıf seçimi.");
    }

    private async Task ListeleriDoldur(DersFormViewModel model)
    {
        model.Ogretmenler = await _uow.Users.QueryInRole(Role.Teacher)
            .Where(k => k.IsActive)
            .OrderBy(k => k.FullName)
            .Select(k => new SelectListItem(k.FullName, k.Id.ToString()))
            .ToListAsync();
        model.Siniflar = (await _uow.Classrooms.Query()
                .OrderBy(s => s.Name)
                .Select(s => new { s.Id, s.Name, Sayi = s.Students.Count })
                .ToListAsync())
            .Select(s => new SelectListItem($"{s.Name} ({s.Sayi} öğrenci)", s.Id.ToString(), model.SinifIdleri.Contains(s.Id)))
            .ToList();
    }
}
