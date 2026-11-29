using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;
using OdevPortali.Services;

namespace OdevPortali.Areas.Admin.Controllers;

public class OdevController : AdminBaseController
{
    private const string Klasor = "odevler";
    private const string EkIzinliUzantilar = ".pdf,.zip,.rar,.docx,.doc,.pptx,.txt,.png,.jpg";
    private const int EkMaksMB = 20;

    private readonly IUnitOfWork _uow;
    private readonly IDosyaService _dosya;

    public OdevController(IUnitOfWork uow, IDosyaService dosya)
    {
        _uow = uow;
        _dosya = dosya;
    }

    public async Task<IActionResult> Index(int? dersId, int sayfa = 1)
    {
        var ogretmenId = OgretmenFiltresi;
        var odevler = await _uow.Odevler.SayfalaAsync(sayfa, 10, q => q
            .Where(o => (ogretmenId == null || o.Ders.OgretmenId == ogretmenId) && (dersId == null || o.DersId == dersId))
            .Include(o => o.Ders).Include(o => o.Teslimler)
            .OrderByDescending(o => o.TeslimTarihi).ThenBy(o => o.Id));

        ViewBag.Dersler = await DersSecenekleri(dersId);
        ViewBag.SeciliDers = dersId;
        ViewData["Title"] = "Ödevler";
        return View(odevler);
    }

    public async Task<IActionResult> Create(int? dersId)
    {
        var model = new OdevFormViewModel { DersId = dersId ?? 0, Dersler = await DersSecenekleri(dersId) };
        ViewData["Title"] = "Yeni Ödev";
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(EkMaksMB * 1024 * 1024 + 1024 * 1024)]
    public async Task<IActionResult> Create(OdevFormViewModel model)
    {
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            model.Dersler = await DersSecenekleri(model.DersId);
            ViewData["Title"] = "Yeni Ödev";
            return View("Form", model);
        }

        var odev = new Odev();
        FormuEntityeAktar(model, odev);
        if (model.EkDosya is not null)
            odev.EkDosyaYolu = await _dosya.KaydetAsync(model.EkDosya, Klasor);

        await _uow.Odevler.AddAsync(odev);
        await _uow.SaveAsync();
        Basari("Ödev yayınlandı.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var odev = await _uow.Odevler.GetDetayAsync(id);
        if (odev is null) return NotFound();
        if (!YetkiliMi(odev)) return Forbid();

        var model = new OdevFormViewModel
        {
            Id = odev.Id,
            Baslik = odev.Baslik,
            Aciklama = odev.Aciklama,
            DersId = odev.DersId,
            TeslimTarihi = odev.TeslimTarihi,
            MaksPuan = odev.MaksPuan,
            GecTeslimeIzin = odev.GecTeslimeIzin,
            IzinliUzantilar = odev.IzinliUzantilar,
            MaksDosyaBoyutuMB = odev.MaksDosyaBoyutuMB,
            MevcutEkDosyaYolu = odev.EkDosyaYolu,
            Dersler = await DersSecenekleri(odev.DersId)
        };
        ViewData["Title"] = "Ödevi Düzenle";
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(EkMaksMB * 1024 * 1024 + 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, OdevFormViewModel model, bool ekDosyaSil = false)
    {
        var odev = await _uow.Odevler.GetDetayAsync(id);
        if (odev is null) return NotFound();
        if (!YetkiliMi(odev)) return Forbid();

        model.Id = id;
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            model.MevcutEkDosyaYolu = odev.EkDosyaYolu;
            model.Dersler = await DersSecenekleri(model.DersId);
            ViewData["Title"] = "Ödevi Düzenle";
            return View("Form", model);
        }

        FormuEntityeAktar(model, odev);

        if (model.EkDosya is not null || ekDosyaSil)
        {
            _dosya.Sil(odev.EkDosyaYolu);
            odev.EkDosyaYolu = model.EkDosya is null ? null : await _dosya.KaydetAsync(model.EkDosya, Klasor);
        }

        await _uow.SaveAsync();
        Basari("Ödev güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var odev = await _uow.Odevler.GetDetayAsync(id);
        if (odev is null) return NotFound();
        if (!YetkiliMi(odev)) return Forbid();

        // Ödeve ait tüm dosyaları diskten de temizle
        _dosya.Sil(odev.EkDosyaYolu);
        foreach (var t in odev.Teslimler) _dosya.Sil(t.DosyaYolu);

        _uow.Odevler.Remove(odev);
        await _uow.SaveAsync();
        Basari("Ödev ve teslimleri silindi.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> EkDosya(int id)
    {
        var odev = await _uow.Odevler.GetDetayAsync(id);
        if (odev is null || odev.EkDosyaYolu is null) return NotFound();
        if (!YetkiliMi(odev)) return Forbid();

        var yol = _dosya.TamYol(odev.EkDosyaYolu);
        if (yol is null || !System.IO.File.Exists(yol)) return NotFound();
        return PhysicalFile(yol, "application/octet-stream", $"{odev.Baslik}{Path.GetExtension(yol)}");
    }

    // ---------- Yardımcılar ----------

    private bool YetkiliMi(Odev odev) => AdminMi || odev.Ders.OgretmenId == AktifKullaniciId;

    private async Task Dogrula(OdevFormViewModel model)
    {
        var dersYetkili = await _uow.Dersler.AnyAsync(d => d.Id == model.DersId && (AdminMi || d.OgretmenId == AktifKullaniciId));
        if (!dersYetkili)
            ModelState.AddModelError(nameof(model.DersId), "Geçerli bir ders seçiniz.");

        if (model.Id == 0 && model.TeslimTarihi <= DateTime.Now)
            ModelState.AddModelError(nameof(model.TeslimTarihi), "Teslim tarihi ileri bir tarih olmalıdır.");

        if (model.EkDosya is not null)
        {
            if (!_dosya.UzantiGecerli(model.EkDosya.FileName, EkIzinliUzantilar))
                ModelState.AddModelError(nameof(model.EkDosya), $"İzin verilen uzantılar: {EkIzinliUzantilar}");
            if (model.EkDosya.Length > EkMaksMB * 1024L * 1024)
                ModelState.AddModelError(nameof(model.EkDosya), $"Dosya en fazla {EkMaksMB} MB olabilir.");
        }

        // ".pdf, zip" gibi girişleri normalize et
        model.IzinliUzantilar = string.Join(",", (model.IzinliUzantilar ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(u => u.StartsWith('.') ? u.ToLowerInvariant() : "." + u.ToLowerInvariant())
            .Distinct());
        if (string.IsNullOrEmpty(model.IzinliUzantilar))
            ModelState.AddModelError(nameof(model.IzinliUzantilar), "En az bir uzantı giriniz.");
    }

    private static void FormuEntityeAktar(OdevFormViewModel m, Odev o)
    {
        o.Baslik = m.Baslik.Trim();
        o.Aciklama = m.Aciklama;
        o.DersId = m.DersId;
        o.TeslimTarihi = m.TeslimTarihi;
        o.MaksPuan = m.MaksPuan;
        o.GecTeslimeIzin = m.GecTeslimeIzin;
        o.IzinliUzantilar = m.IzinliUzantilar;
        o.MaksDosyaBoyutuMB = m.MaksDosyaBoyutuMB;
    }

    private async Task<List<SelectListItem>> DersSecenekleri(int? secili) =>
        await _uow.Dersler.Query()
            .Where(d => AdminMi || d.OgretmenId == AktifKullaniciId)
            .OrderBy(d => d.Kod)
            .Select(d => new SelectListItem($"{d.Kod} - {d.Ad}", d.Id.ToString(), d.Id == secili))
            .ToListAsync();
}
