using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Extensions;
using OdevPortali.Models;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Controllers;

public class HomeController : Controller
{
    private readonly IUnitOfWork _uow;

    public HomeController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        var model = new OgrenciAnaSayfaViewModel();
        var ogrenciMi = User.IsInRole(nameof(Rol.Ogrenci));
        var id = User.GetUserId();

        // Genel duyurular herkese, ders duyuruları yalnızca o derse kayıtlı öğrenciye
        model.Duyurular = await _uow.Duyurular.Query()
            .Where(d => d.DersId == null || (ogrenciMi && d.Ders!.Kayitlar.Any(k => k.OgrenciId == id)))
            .Include(d => d.Ders)
            .OrderByDescending(d => d.OlusturmaTarihi)
            .Take(6)
            .ToListAsync();

        if (ogrenciMi)
        {
            var odevler = (await _uow.Odevler.GetOgrenciOdevleriAsync(id))
                .Select(o => new OgrenciOdevItem { Odev = o, Teslim = o.Teslimler.FirstOrDefault() })
                .ToList();

            model.YaklasanOdevler = odevler
                .Where(x => x.Teslim is null && !x.Odev.SuresiDolduMu)
                .OrderBy(x => x.Odev.TeslimTarihi)
                .Take(5)
                .ToList();

            model.SonNotlar = odevler
                .Where(x => x.Durum == OgrenciOdevDurumu.Notlandirildi)
                .OrderByDescending(x => x.Teslim!.NotlandirmaTarihi)
                .Take(5)
                .ToList();
        }

        return View(model);
    }

    public IActionResult Privacy() => View();

    [Route("Home/StatusCode")]
    public IActionResult StatusCodePage(int code)
    {
        ViewBag.Code = code;
        return View("StatusCode");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
