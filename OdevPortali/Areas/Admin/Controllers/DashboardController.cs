using Microsoft.AspNetCore.Mvc;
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
}
