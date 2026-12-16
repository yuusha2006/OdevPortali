using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Areas.Admin.Controllers;

/// <summary>
/// Sınıf (öğrenci grubu) yönetimi. Öğrenciler sınıflara Kullanıcılar sayfasından (veya kayıt olurken) atanır;
/// dersler sınıflara ders formundan açılır. Bu sayfa sınıfları ve içeriklerini yönetir.
/// </summary>
[Authorize(Policy = Yetkiler.SinifYonet)]
public class SinifController : AdminBaseController
{
    private readonly IUnitOfWork _uow;

    public SinifController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Sınıflar";
        var siniflar = await _uow.Classrooms.Query()
            .OrderBy(s => s.Name)
            .Select(s => new SinifListeItem
            {
                Id = s.Id,
                Ad = s.Name,
                Aciklama = s.Description,
                OgrenciSayisi = s.Students.Count,
                Dersler = s.Courses.OrderBy(cc => cc.Course.Code).Select(cc => cc.Course.Code).ToList()
            })
            .ToListAsync();
        return View(siniflar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var sinif = await _uow.Classrooms.Query()
            .Where(s => s.Id == id)
            .Select(s => new
            {
                s.Id, s.Name, s.Description,
                Ogrenciler = s.Students.OrderBy(u => u.FullName)
                    .Select(u => new { u.Id, u.FullName, u.StudentNumber, u.Email, u.IsActive }).ToList(),
                Dersler = s.Courses.OrderBy(cc => cc.Course.Code)
                    .Select(cc => new { cc.Course.Code, cc.Course.Name, Ogretmen = cc.Course.Teacher.FullName }).ToList()
            })
            .FirstOrDefaultAsync();
        if (sinif is null) return NotFound();

        ViewData["Title"] = sinif.Name;
        return View(new SinifDetayViewModel
        {
            Id = sinif.Id,
            Ad = sinif.Name,
            Aciklama = sinif.Description,
            Ogrenciler = sinif.Ogrenciler.Select(o => (o.Id, o.FullName, o.StudentNumber, o.Email ?? "", o.IsActive)).ToList(),
            Dersler = sinif.Dersler.Select(d => (d.Code, d.Name, d.Ogretmen)).ToList()
        });
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Yeni Sınıf";
        return View("Form", new SinifFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SinifFormViewModel model)
    {
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Yeni Sınıf";
            return View("Form", model);
        }

        await _uow.Classrooms.AddAsync(new Classroom { Name = model.Ad.Trim(), Description = Bosluk(model.Aciklama) });
        await _uow.SaveAsync();
        Basari($"'{model.Ad.Trim()}' sınıfı oluşturuldu. Öğrencileri Kullanıcılar sayfasından bu sınıfa atayabilir, dersleri ders formundan bu sınıfa açabilirsiniz.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var sinif = await _uow.Classrooms.GetByIdAsync(id);
        if (sinif is null) return NotFound();
        ViewData["Title"] = "Sınıfı Düzenle";
        return View("Form", new SinifFormViewModel { Id = sinif.Id, Ad = sinif.Name, Aciklama = sinif.Description });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SinifFormViewModel model)
    {
        var sinif = await _uow.Classrooms.GetByIdAsync(id);
        if (sinif is null) return NotFound();

        model.Id = id;
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Sınıfı Düzenle";
            return View("Form", model);
        }

        sinif.Name = model.Ad.Trim();
        sinif.Description = Bosluk(model.Aciklama);
        await _uow.SaveAsync();
        Basari("Sınıf güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var sinif = await _uow.Classrooms.GetByIdAsync(id);
        if (sinif is null) return NotFound();

        var ogrenciSayisi = await _uow.Users.CountAsync(u => u.ClassroomId == id);
        if (ogrenciSayisi > 0)
        {
            Hata($"'{sinif.Name}' sınıfında {ogrenciSayisi} öğrenci var. Önce öğrencileri başka bir sınıfa atayın.");
            return RedirectToAction(nameof(Index));
        }

        // Sınıfın ders ve ödev bağlantıları (DersSiniflari, OdevSiniflari) cascade ile silinir
        _uow.Classrooms.Remove(sinif);
        await _uow.SaveAsync();
        Basari($"'{sinif.Name}' sınıfı silindi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------

    private static string? Bosluk(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private async Task Dogrula(SinifFormViewModel model)
    {
        var ad = model.Ad?.Trim();
        if (!string.IsNullOrEmpty(ad) && await _uow.Classrooms.AnyAsync(s => s.Name == ad && s.Id != model.Id))
            ModelState.AddModelError(nameof(model.Ad), "Bu adda bir sınıf zaten var.");
    }
}
