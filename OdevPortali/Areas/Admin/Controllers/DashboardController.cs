using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Areas.Admin.Controllers;

public class DashboardController : AdminBaseController
{
    private readonly IUnitOfWork _uow;

    public DashboardController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        var ogrId = OgretmenFiltresi;

        var model = new DashboardViewModel
        {
            ToplamOgrenci = await _uow.Kullanicilar.CountAsync(k => k.Rol == Rol.Ogrenci),
            ToplamOgretmen = await _uow.Kullanicilar.CountAsync(k => k.Rol == Rol.Ogretmen),
            ToplamDers = ogrId is null
                ? await _uow.Dersler.CountAsync()
                : await _uow.Dersler.CountAsync(d => d.OgretmenId == ogrId),
            ToplamOdev = ogrId is null
                ? await _uow.Odevler.CountAsync()
                : await _uow.Odevler.CountAsync(o => o.Ders.OgretmenId == ogrId),
            BekleyenTeslim = await _uow.Teslimler.CountAsync(t =>
                t.Durum == TeslimDurumu.Bekliyor && (ogrId == null || t.Odev.Ders.OgretmenId == ogrId)),
            GecTeslim = await _uow.Teslimler.CountAsync(t =>
                t.GecTeslimMi && (ogrId == null || t.Odev.Ders.OgretmenId == ogrId)),
            SonTeslimler = (await _uow.Teslimler.GetSonTeslimlerAsync(8, ogrId))
                .Select(t => new SonTeslimItem
                {
                    TeslimId = t.Id,
                    OgrenciAdi = t.Ogrenci.AdSoyad,
                    OdevBaslik = t.Odev.Baslik,
                    DersAdi = t.Odev.Ders.Ad,
                    TeslimTarihi = t.TeslimTarihi,
                    GecMi = t.GecTeslimMi
                }).ToList()
        };

        return View(model);
    }

    /// <summary>
    /// AJAX: genel bakış grafiklerinin verisini JSON olarak döner.
    /// Öğretmen yalnızca kendi derslerinin verisini görür.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Istatistik()
    {
        var ogrId = OgretmenFiltresi;

        var dersler = await _uow.Dersler.Query()
            .Where(d => ogrId == null || d.OgretmenId == ogrId)
            .OrderBy(d => d.Kod)
            .Select(d => new
            {
                d.Kod,
                d.Ad,
                OgrenciSayisi = d.Kayitlar.Count,
                OdevSayisi = d.Odevler.Count,
                TeslimSayisi = d.Odevler.SelectMany(o => o.Teslimler).Count()
            })
            .ToListAsync();

        var durumlar = await _uow.Teslimler.Query()
            .Where(t => ogrId == null || t.Odev.Ders.OgretmenId == ogrId)
            .GroupBy(t => t.Durum)
            .Select(g => new { Durum = g.Key, Adet = g.Count() })
            .ToListAsync();

        int Adet(TeslimDurumu d) => durumlar.FirstOrDefault(x => x.Durum == d)?.Adet ?? 0;

        return Json(new
        {
            dersler = dersler.Select(d => new
            {
                kod = d.Kod,
                ad = d.Ad,
                teslim = d.TeslimSayisi,
                // Kayıtlı her öğrencinin her ödevi teslim etmesi beklenir
                eksik = Math.Max(0, d.OgrenciSayisi * d.OdevSayisi - d.TeslimSayisi)
            }),
            durumlar = new
            {
                bekliyor = Adet(TeslimDurumu.Bekliyor),
                notlandirildi = Adet(TeslimDurumu.Notlandirildi),
                iadeEdildi = Adet(TeslimDurumu.IadeEdildi)
            }
        });
    }
}
