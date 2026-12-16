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
        var ogrenciMi = User.IsInRole(nameof(Role.Student));
        var id = User.GetUserId();

        // Genel duyurular herkese, ders duyuruları yalnızca dersin açık olduğu sınıftaki öğrenciye
        model.Duyurular = await _uow.Announcements.Query()
            .Where(d => d.CourseId == null || (ogrenciMi && d.Course!.Classrooms.Any(cc => cc.Classroom.Students.Any(s => s.Id == id))))
            .Include(d => d.Course)
            .OrderByDescending(d => d.CreatedAt)
            .Take(6)
            .ToListAsync();

        if (ogrenciMi)
        {
            var odevler = (await _uow.Assignments.GetStudentAssignmentsAsync(id))
                .Select(o => new OgrenciOdevItem { Odev = o, Teslim = o.Submissions.FirstOrDefault() })
                .ToList();

            // Öğrencinin hâlâ bir şey yapması gereken ödevler: teslim edilmemiş (geç teslime açık olanlar dahil)
            // veya iade edilmiş. Ödevlerim sayfasındaki "Bekleyen" filtresiyle aynı kural.
            model.YaklasanOdevler = odevler
                .Where(x => x.Durum is OgrenciOdevDurumu.TeslimEdilmedi or OgrenciOdevDurumu.IadeEdildi)
                .OrderBy(x => x.Odev.DueDate)
                .Take(5)
                .ToList();

            model.SonNotlar = odevler
                .Where(x => x.Durum == OgrenciOdevDurumu.Notlandirildi)
                .OrderByDescending(x => x.Teslim!.GradedAt)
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
