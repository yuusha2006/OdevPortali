using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Areas.Admin.Controllers;

public class DuyuruController : AdminBaseController
{
    private readonly IUnitOfWork _uow;

    public DuyuruController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        // Öğretmen: kendi derslerinin duyuruları. Admin: hepsi.
        var duyurular = await _uow.Duyurular.Query()
            .Where(d => AdminMi || (d.Ders != null && d.Ders.OgretmenId == AktifKullaniciId))
            .Include(d => d.Ders)
            .Include(d => d.Yazar)
            .OrderByDescending(d => d.OlusturmaTarihi)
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

        await _uow.Duyurular.AddAsync(new Duyuru
        {
            Baslik = model.Baslik.Trim(),
            Icerik = model.Icerik,
            DersId = model.DersId,
            YazarId = AktifKullaniciId
        });
        await _uow.SaveAsync();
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
            Id = duyuru.Id, Baslik = duyuru.Baslik, Icerik = duyuru.Icerik, DersId = duyuru.DersId,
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

        duyuru.Baslik = model.Baslik.Trim();
        duyuru.Icerik = model.Icerik;
        duyuru.DersId = model.DersId;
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

        _uow.Duyurular.Remove(duyuru);
        await _uow.SaveAsync();
        Basari("Duyuru silindi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------

    private Task<Duyuru?> Getir(int id) =>
        _uow.Duyurular.Query().Include(d => d.Ders).FirstOrDefaultAsync(d => d.Id == id);

    private bool YetkiliMi(Duyuru d) => AdminMi || (d.Ders is not null && d.Ders.OgretmenId == AktifKullaniciId);

    private async Task Dogrula(DuyuruFormViewModel model)
    {
        if (model.DersId is null)
        {
            // Genel (site geneli) duyuruyu yalnızca Admin yayınlayabilir
            if (!AdminMi) ModelState.AddModelError(nameof(model.DersId), "Bir ders seçiniz.");
            return;
        }
        if (!await _uow.Dersler.AnyAsync(d => d.Id == model.DersId && (AdminMi || d.OgretmenId == AktifKullaniciId)))
            ModelState.AddModelError(nameof(model.DersId), "Geçerli bir ders seçiniz.");
    }

    private async Task<List<SelectListItem>> DersSecenekleri() =>
        await _uow.Dersler.Query()
            .Where(d => AdminMi || d.OgretmenId == AktifKullaniciId)
            .OrderBy(d => d.Kod)
            .Select(d => new SelectListItem($"{d.Kod} - {d.Ad}", d.Id.ToString()))
            .ToListAsync();
}
