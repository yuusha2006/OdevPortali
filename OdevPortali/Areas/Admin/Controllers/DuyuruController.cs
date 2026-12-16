using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;
using OdevPortali.Services;

namespace OdevPortali.Areas.Admin.Controllers;

[Authorize(Policy = Yetkiler.DuyuruYonet)]
public class DuyuruController : AdminBaseController
{
    private readonly IUnitOfWork _uow;

    private readonly IBildirimService _bildirim;

    public DuyuruController(IUnitOfWork uow, IBildirimService bildirim)
    {
        _uow = uow;
        _bildirim = bildirim;
    }

    public async Task<IActionResult> Index()
    {
        // Öğretmen: kendi derslerinin duyuruları. Admin: hepsi.
        var duyurular = await _uow.Announcements.Query()
            .Where(d => TumDerslereErisim || (d.Course != null && d.Course.TeacherId == AktifKullaniciId))
            .Include(d => d.Course)
            .Include(d => d.Author)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
        ViewData["Title"] = "Duyurular";
        return View(duyurular);
    }

    public async Task<IActionResult> Create()
    {
        var model = new DuyuruFormViewModel { Dersler = await DersSecenekleri() };
        ViewData["Title"] = "Yeni Duyuru";
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DuyuruFormViewModel model)
    {
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            model.Dersler = await DersSecenekleri();
            ViewData["Title"] = "Yeni Duyuru";
            return View("Form", model);
        }

        await _uow.Announcements.AddAsync(new Announcement
        {
            Title = model.Baslik.Trim(),
            Content = model.Icerik,
            CourseId = model.DersId,
            AuthorId = AktifKullaniciId
        });
        await _uow.SaveAsync();

        // SignalR: ders duyurusu o derse kayıtlı öğrencilere, genel duyuru bütün öğrencilere anında bildirilir
        if (model.DersId is int dersId)
        {
            var ders = await _uow.Courses.Query().Where(d => d.Id == dersId)
                .Select(d => new { d.Code, Ogrenciler = d.Classrooms.SelectMany(cc => cc.Classroom.Students.Select(s => s.Id)).ToList() })
                .FirstAsync();
            await _bildirim.YeniDuyuruAsync(ders.Ogrenciler, model.Baslik.Trim(), ders.Code);
        }
        else
            await _bildirim.YeniDuyuruAsync(null, model.Baslik.Trim(), null);

        Basari("Duyuru yayınlandı.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var duyuru = await Getir(id);
        if (duyuru is null) return NotFound();
        if (!YetkiliMi(duyuru)) return Forbid();

        var model = new DuyuruFormViewModel
        {
            Id = duyuru.Id, Baslik = duyuru.Title, Icerik = duyuru.Content, DersId = duyuru.CourseId,
            Dersler = await DersSecenekleri()
        };
        ViewData["Title"] = "Duyuruyu Düzenle";
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DuyuruFormViewModel model)
    {
        var duyuru = await Getir(id);
        if (duyuru is null) return NotFound();
        if (!YetkiliMi(duyuru)) return Forbid();

        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.Dersler = await DersSecenekleri();
            ViewData["Title"] = "Duyuruyu Düzenle";
            return View("Form", model);
        }

        duyuru.Title = model.Baslik.Trim();
        duyuru.Content = model.Icerik;
        duyuru.CourseId = model.DersId;
        await _uow.SaveAsync();
        Basari("Duyuru güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var duyuru = await Getir(id);
        if (duyuru is null) return NotFound();
        if (!YetkiliMi(duyuru)) return Forbid();

        _uow.Announcements.Remove(duyuru);
        await _uow.SaveAsync();
        Basari("Duyuru silindi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------

    private Task<Announcement?> Getir(int id) =>
        _uow.Announcements.Query().Include(d => d.Course).FirstOrDefaultAsync(d => d.Id == id);

    private bool YetkiliMi(Announcement d) => TumDerslereErisim || (d.Course is not null && d.Course.TeacherId == AktifKullaniciId);

    private async Task Dogrula(DuyuruFormViewModel model)
    {
        if (model.DersId is null)
        {
            // Genel (site geneli) duyuruyu yalnızca Admin yayınlayabilir
            if (!TumDerslereErisim) ModelState.AddModelError(nameof(model.DersId), "Bir ders seçiniz.");
            return;
        }
        if (!await _uow.Courses.AnyAsync(d => d.Id == model.DersId && (TumDerslereErisim || d.TeacherId == AktifKullaniciId)))
            ModelState.AddModelError(nameof(model.DersId), "Geçerli bir ders seçiniz.");
    }

    private async Task<List<SelectListItem>> DersSecenekleri() =>
        await _uow.Courses.Query()
            .Where(d => TumDerslereErisim || d.TeacherId == AktifKullaniciId)
            .OrderBy(d => d.Code)
            .Select(d => new SelectListItem($"{d.Code} - {d.Name}", d.Id.ToString()))
            .ToListAsync();
}
