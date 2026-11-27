using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Areas.Admin.Controllers;

public class DersController : AdminBaseController
{
    private readonly IUnitOfWork _uow;

    public DersController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        var dersler = await _uow.Dersler.Query()
            .Where(d => AdminMi || d.OgretmenId == AktifKullaniciId)
            .Include(d => d.Ogretmen)
            .Include(d => d.Kayitlar)
            .Include(d => d.Odevler)
            .OrderBy(d => d.Kod)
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
        if (!AdminMi) model.OgretmenId = AktifKullaniciId;
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            await OgretmenListesiDoldur(model);
            ViewData["Title"] = "Yeni Ders";
            return View("Form", model);
        }

        await _uow.Dersler.AddAsync(new Ders
        {
            Kod = model.Kod.Trim().ToUpperInvariant(),
            Ad = model.Ad.Trim(),
            Aciklama = model.Aciklama,
            AktifMi = model.AktifMi,
            OgretmenId = model.OgretmenId
        });
        await _uow.SaveAsync();
        Basari("Ders oluşturuldu.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var ders = await _uow.Dersler.GetByIdAsync(id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        var model = new DersFormViewModel
        {
            Id = ders.Id, Kod = ders.Kod, Ad = ders.Ad, Aciklama = ders.Aciklama,
            AktifMi = ders.AktifMi, OgretmenId = ders.OgretmenId
        };
        await OgretmenListesiDoldur(model);
        ViewData["Title"] = "Dersi Düzenle";
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DersFormViewModel model)
    {
        var ders = await _uow.Dersler.GetByIdAsync(id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        model.Id = id;
        if (!AdminMi) model.OgretmenId = ders.OgretmenId;
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            await OgretmenListesiDoldur(model);
            ViewData["Title"] = "Dersi Düzenle";
            return View("Form", model);
        }

        ders.Kod = model.Kod.Trim().ToUpperInvariant();
        ders.Ad = model.Ad.Trim();
        ders.Aciklama = model.Aciklama;
        ders.AktifMi = model.AktifMi;
        ders.OgretmenId = model.OgretmenId;
        await _uow.SaveAsync();
        Basari("Ders güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var ders = await _uow.Dersler.GetByIdAsync(id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        if (await _uow.Odevler.AnyAsync(o => o.DersId == id))
        {
            Hata("Bu derse ait ödevler var. Önce ödevleri silin veya dersi pasif yapın.");
            return RedirectToAction(nameof(Index));
        }

        _uow.Dersler.Remove(ders);
        await _uow.SaveAsync();
        Basari("Ders silindi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Öğrenci kayıtları ----------

    public async Task<IActionResult> Ogrenciler(int id)
    {
        var ders = await _uow.Dersler.Query()
            .Include(d => d.Kayitlar).ThenInclude(k => k.Ogrenci)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        var kayitliIdler = ders.Kayitlar.Select(k => k.OgrenciId).ToList();
        var eklenebilir = await _uow.Kullanicilar.Query()
            .Where(k => k.Rol == Rol.Ogrenci && k.AktifMi && !kayitliIdler.Contains(k.Id))
            .OrderBy(k => k.AdSoyad)
            .Select(k => new SelectListItem($"{k.AdSoyad} ({k.OgrenciNo})", k.Id.ToString()))
            .ToListAsync();

        var model = new DersOgrencileriViewModel
        {
            DersId = ders.Id,
            DersAdi = ders.Ad,
            DersKodu = ders.Kod,
            Kayitlilar = ders.Kayitlar
                .OrderBy(k => k.Ogrenci.AdSoyad)
                .Select(k => (k.Id, k.OgrenciId, k.Ogrenci.AdSoyad, k.Ogrenci.OgrenciNo, k.Ogrenci.Email, k.OlusturmaTarihi))
                .ToList(),
            EklenebilirOgrenciler = eklenebilir
        };
        ViewData["Title"] = $"{ders.Kod} - Kayıtlı Öğrenciler";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> OgrenciEkle(int dersId, int ogrenciId)
    {
        var ders = await _uow.Dersler.GetByIdAsync(dersId);
        if (ders is null) return NotFound();
        if (!YetkiliMi(ders)) return Forbid();

        var ogrenciVar = await _uow.Kullanicilar.AnyAsync(k => k.Id == ogrenciId && k.Rol == Rol.Ogrenci);
        var zatenKayitli = await _uow.DersKayitlari.AnyAsync(k => k.DersId == dersId && k.OgrenciId == ogrenciId);
        if (ogrenciVar && !zatenKayitli)
        {
            await _uow.DersKayitlari.AddAsync(new DersKayit { DersId = dersId, OgrenciId = ogrenciId });
            await _uow.SaveAsync();
            Basari("Öğrenci derse eklendi.");
        }
        return RedirectToAction(nameof(Ogrenciler), new { id = dersId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> OgrenciCikar(int kayitId)
    {
        var kayit = await _uow.DersKayitlari.Query().Include(k => k.Ders)
            .FirstOrDefaultAsync(k => k.Id == kayitId);
        if (kayit is null) return NotFound();
        if (!YetkiliMi(kayit.Ders)) return Forbid();

        _uow.DersKayitlari.Remove(kayit);
        await _uow.SaveAsync();
        Basari("Öğrenci dersten çıkarıldı.");
        return RedirectToAction(nameof(Ogrenciler), new { id = kayit.DersId });
    }

    // ---------- Yardımcılar ----------

    private bool YetkiliMi(Ders ders) => AdminMi || ders.OgretmenId == AktifKullaniciId;

    private async Task Dogrula(DersFormViewModel model)
    {
        var kod = model.Kod?.Trim().ToUpperInvariant();
        if (kod is not null && await _uow.Dersler.AnyAsync(d => d.Kod == kod && d.Id != model.Id))
            ModelState.AddModelError(nameof(model.Kod), "Bu ders kodu zaten kullanılıyor.");

        if (!await _uow.Kullanicilar.AnyAsync(k => k.Id == model.OgretmenId && k.Rol == Rol.Ogretmen))
            ModelState.AddModelError(nameof(model.OgretmenId), "Geçerli bir öğretmen seçiniz.");
    }

    private async Task OgretmenListesiDoldur(DersFormViewModel model)
    {
        model.Ogretmenler = await _uow.Kullanicilar.Query()
            .Where(k => k.Rol == Rol.Ogretmen && k.AktifMi)
            .OrderBy(k => k.AdSoyad)
            .Select(k => new SelectListItem(k.AdSoyad, k.Id.ToString()))
            .ToListAsync();
    }
}
