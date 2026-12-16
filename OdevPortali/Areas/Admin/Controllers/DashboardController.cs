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

    public async Task<IActionResult> Index() => View(await OzetModelAsync());

    /// <summary>
    /// AJAX: sayaçlar ve son teslimlerin güncel hali (partial HTML). SignalR "sayacGuncelle" bildirimi
    /// gelince genel bakış sayfası bunu çağırır; sayfa yenilenmeden yalnızca bu bölümler değişir.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Ozet() => PartialView("_Ozet", await OzetModelAsync());

    private async Task<DashboardViewModel> OzetModelAsync()
    {
        var ogrId = OgretmenFiltresi;

        var model = new DashboardViewModel
        {
            ToplamOgrenci = await _uow.Users.QueryInRole(Role.Student).CountAsync(),
            ToplamOgretmen = await _uow.Users.QueryInRole(Role.Teacher).CountAsync(),
            ToplamDers = ogrId is null
                ? await _uow.Courses.CountAsync()
                : await _uow.Courses.CountAsync(d => d.TeacherId == ogrId),
            ToplamOdev = ogrId is null
                ? await _uow.Assignments.CountAsync()
                : await _uow.Assignments.CountAsync(o => o.Course.TeacherId == ogrId),
            BekleyenTeslim = await _uow.Submissions.CountAsync(t =>
                t.Status == SubmissionStatus.Pending && (ogrId == null || t.Assignment.Course.TeacherId == ogrId)),
            GecTeslim = await _uow.Submissions.CountAsync(t =>
                t.IsLate && (ogrId == null || t.Assignment.Course.TeacherId == ogrId)),
            SonTeslimler = (await _uow.Submissions.GetRecentAsync(8, ogrId))
                .Select(t => new SonTeslimItem
                {
                    TeslimId = t.Id,
                    OgrenciAdi = t.Student.FullName,
                    OdevBaslik = t.Assignment.Title,
                    DersAdi = t.Assignment.Course.Name,
                    TeslimTarihi = t.SubmittedAt,
                    GecMi = t.IsLate
                }).ToList()
        };

        return model;
    }

    /// <summary>
    /// AJAX: genel bakış grafiklerinin verisini JSON olarak döner.
    /// Öğretmen yalnızca kendi derslerinin verisini görür.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Istatistik()
    {
        var ogrId = OgretmenFiltresi;

        var dersler = await _uow.Courses.Query()
            .Where(d => ogrId == null || d.TeacherId == ogrId)
            .OrderBy(d => d.Code)
            .Select(d => new
            {
                d.Code,
                d.Name,
                // Beklenen teslim: her ödev için, ödevin verildiği sınıflardaki öğrenci sayısı
                BeklenenTeslim = d.Assignments.SelectMany(o => o.Classrooms).SelectMany(ac => ac.Classroom.Students).Count(),
                TeslimSayisi = d.Assignments.SelectMany(o => o.Submissions).Count()
            })
            .ToListAsync();

        var durumlar = await _uow.Submissions.Query()
            .Where(t => ogrId == null || t.Assignment.Course.TeacherId == ogrId)
            .GroupBy(t => t.Status)
            .Select(g => new { Durum = g.Key, Adet = g.Count() })
            .ToListAsync();

        int Adet(SubmissionStatus d) => durumlar.FirstOrDefault(x => x.Durum == d)?.Adet ?? 0;

        return Json(new
        {
            dersler = dersler.Select(d => new
            {
                kod = d.Code,
                ad = d.Name,
                teslim = d.TeslimSayisi,
                // Ödevin verildiği sınıflardaki her öğrencinin teslim etmesi beklenir
                eksik = Math.Max(0, d.BeklenenTeslim - d.TeslimSayisi)
            }),
            durumlar = new
            {
                bekliyor = Adet(SubmissionStatus.Pending),
                notlandirildi = Adet(SubmissionStatus.Graded),
                iadeEdildi = Adet(SubmissionStatus.Returned)
            }
        });
    }
}
