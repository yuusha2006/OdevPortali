using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;
using OdevPortali.Services;

namespace OdevPortali.Areas.Admin.Controllers;

public class TeslimController : AdminBaseController
{
    private readonly IUnitOfWork _uow;
    private readonly IDosyaService _dosya;

    public TeslimController(IUnitOfWork uow, IDosyaService dosya)
    {
        _uow = uow;
        _dosya = dosya;
    }

    /// <summary>Ödev bazında teslim özetleri.</summary>
    public async Task<IActionResult> Index(int sayfa = 1)
    {
        var adminMi = AdminMi;
        var benimId = AktifKullaniciId;
        var odevler = await _uow.Odevler.SayfalaAsync(sayfa, 10, q => q
            .Where(o => adminMi || o.Ders.OgretmenId == benimId)
            .Include(o => o.Ders).ThenInclude(d => d.Kayitlar)
            .Include(o => o.Teslimler)
            .OrderByDescending(o => o.TeslimTarihi).ThenBy(o => o.Id));
        ViewData["Title"] = "Teslimler";
        return View(odevler);
    }

    /// <summary>Tek bir ödevin teslimleri + teslim etmeyen öğrenciler.</summary>
    public async Task<IActionResult> Odev(int id)
    {
        var odev = await _uow.Odevler.Query()
            .Include(o => o.Ders).ThenInclude(d => d.Kayitlar).ThenInclude(k => k.Ogrenci)
            .Include(o => o.Teslimler)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (odev is null) return NotFound();
        if (!AdminMi && odev.Ders.OgretmenId != AktifKullaniciId) return Forbid();

        var model = new OdevTeslimleriViewModel
        {
            Odev = odev,
            Satirlar = odev.Ders.Kayitlar
                .Select(k => new TeslimSatiri
                {
                    OgrenciId = k.OgrenciId,
                    AdSoyad = k.Ogrenci.AdSoyad,
                    OgrenciNo = k.Ogrenci.OgrenciNo,
                    Teslim = odev.Teslimler.FirstOrDefault(t => t.OgrenciId == k.OgrenciId)
                })
                .OrderBy(s => s.Teslim is null).ThenBy(s => s.AdSoyad)
                .ToList()
        };
        ViewData["Title"] = $"{odev.Baslik} - Teslimler";
        return View(model);
    }

    /// <summary>AJAX: teslimi notlandırır, JSON döner.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Notlandir([FromBody] NotlandirViewModel model)
    {
        var teslim = await _uow.Teslimler.Query()
            .Include(t => t.Odev).ThenInclude(o => o.Ders)
            .FirstOrDefaultAsync(t => t.Id == model.TeslimId);
        if (teslim is null)
            return NotFound(new { basarili = false, mesaj = "Teslim bulunamadı." });
        if (!AdminMi && teslim.Odev.Ders.OgretmenId != AktifKullaniciId)
            return StatusCode(403, new { basarili = false, mesaj = "Bu teslimi notlandırma yetkiniz yok." });
        var geriBildirim = string.IsNullOrWhiteSpace(model.GeriBildirim) ? null : model.GeriBildirim.Trim();

        if (model.IadeEt)
        {
            // İade: puan verilmez, öğrenci neyi düzelteceğini geri bildirimden okur ve yeniden yükler
            if (geriBildirim is null)
                return BadRequest(new { basarili = false, mesaj = "İade ederken öğrencinin neyi düzelteceğini geri bildirime yazın." });
            teslim.Puan = null;
            teslim.Durum = TeslimDurumu.IadeEdildi;
        }
        else
        {
            if (!ModelState.IsValid || model.Puan is null || model.Puan < 0 || model.Puan > teslim.Odev.MaksPuan)
                return BadRequest(new { basarili = false, mesaj = $"Puan 0 ile {teslim.Odev.MaksPuan} arasında olmalıdır." });
            teslim.Puan = model.Puan;
            teslim.Durum = TeslimDurumu.Notlandirildi;
        }

        teslim.GeriBildirim = geriBildirim;
        teslim.NotlandirmaTarihi = DateTime.Now;
        await _uow.SaveAsync();

        return Json(new
        {
            basarili = true,
            mesaj = model.IadeEt ? "Teslim iade edildi. Öğrenci dosyasını yeniden yükleyebilir." : "Not kaydedildi.",
            durum = teslim.Durum.ToString(),
            puan = teslim.Puan,
            maksPuan = teslim.Odev.MaksPuan,
            geriBildirim = teslim.GeriBildirim
        });
    }

    public async Task<IActionResult> Indir(int id)
    {
        var teslim = await _uow.Teslimler.Query()
            .Include(t => t.Odev).ThenInclude(o => o.Ders)
            .Include(t => t.Ogrenci)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (teslim is null) return NotFound();
        if (!AdminMi && teslim.Odev.Ders.OgretmenId != AktifKullaniciId) return Forbid();

        var yol = _dosya.TamYol(teslim.DosyaYolu);
        if (yol is null || !System.IO.File.Exists(yol)) return NotFound();

        var ad = $"{teslim.Ogrenci.OgrenciNo}_{teslim.Ogrenci.AdSoyad}_{teslim.OrijinalDosyaAdi}";
        return PhysicalFile(yol, "application/octet-stream", ad);
    }
}
