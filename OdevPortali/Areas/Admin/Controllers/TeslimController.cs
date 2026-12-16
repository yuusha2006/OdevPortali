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

[Authorize(Policy = Yetkiler.TeslimNotlandir)]
public class TeslimController : AdminBaseController
{
    private readonly IUnitOfWork _uow;
    private readonly IDosyaService _dosya;
    private readonly IBildirimService _bildirim;

    public TeslimController(IUnitOfWork uow, IDosyaService dosya, IBildirimService bildirim)
    {
        _uow = uow;
        _dosya = dosya;
        _bildirim = bildirim;
    }

    /// <summary>
    /// Ödev bazında teslim özetleri. Sınıf seçilirse yalnızca o sınıfa verilen ödevler listelenir ve
    /// teslim oranı o sınıfın öğrencilerine göre hesaplanır.
    /// </summary>
    public async Task<IActionResult> Index(int? sinifId, int sayfa = 1)
    {
        var tumDersler = TumDerslereErisim;
        var benimId = AktifKullaniciId;
        var odevler = await _uow.Assignments.GetPagedAsync(sayfa, 10, q => q
            .Where(o => (tumDersler || o.Course.TeacherId == benimId)
                        && (sinifId == null || o.Classrooms.Any(ac => ac.ClassroomId == sinifId)))
            .Include(o => o.Course)
            .Include(o => o.Classrooms).ThenInclude(ac => ac.Classroom).ThenInclude(s => s.Students)
            .Include(o => o.Submissions).ThenInclude(t => t.Student)
            .AsSplitQuery()
            .OrderByDescending(o => o.DueDate).ThenBy(o => o.Id));

        // Filtre seçenekleri: kullanıcının derslerinin açık olduğu sınıflar
        ViewBag.Siniflar = await _uow.Classrooms.Query()
            .Where(s => s.Courses.Any(cc => tumDersler || cc.Course.TeacherId == benimId))
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem(s.Name, s.Id.ToString(), s.Id == sinifId))
            .ToListAsync();
        ViewBag.SinifId = sinifId;
        ViewData["Title"] = "Teslimler";
        return View(odevler);
    }

    /// <summary>
    /// Tek bir ödevin teslimleri + teslim etmeyen öğrenciler, sınıf sınıf. Varsayılan olarak ödevin ilk sınıfı açılır;
    /// "Tüm sınıflar" seçilirse (tumu=true) ödevin bütün sınıfları birlikte listelenir.
    /// </summary>
    public async Task<IActionResult> Odev(int id, int? sinifId, bool tumu = false)
    {
        var odev = await _uow.Assignments.Query()
            .Include(o => o.Course)
            .Include(o => o.Classrooms).ThenInclude(ac => ac.Classroom).ThenInclude(s => s.Students)
            .Include(o => o.Submissions)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == id);
        if (odev is null) return NotFound();
        if (!TumDerslereErisim && odev.Course.TeacherId != AktifKullaniciId) return Forbid();

        var siniflar = odev.Classrooms.Select(ac => ac.Classroom).OrderBy(s => s.Name).ToList();
        var secili = tumu ? null : siniflar.FirstOrDefault(s => s.Id == sinifId) ?? siniflar.FirstOrDefault();
        var gosterilen = secili is null ? siniflar : new List<Classroom> { secili };

        var model = new OdevTeslimleriViewModel
        {
            Odev = odev,
            Siniflar = siniflar.Select(s => (s.Id, s.Name, s.Students.Count)).ToList(),
            SeciliSinifId = secili?.Id,
            Satirlar = gosterilen
                .SelectMany(s => s.Students.Select(o => new TeslimSatiri
                {
                    OgrenciId = o.Id,
                    AdSoyad = o.FullName,
                    OgrenciNo = o.StudentNumber,
                    SinifAdi = s.Name,
                    Teslim = odev.Submissions.FirstOrDefault(t => t.StudentId == o.Id)
                }))
                .OrderBy(s => s.Teslim is null).ThenBy(s => s.AdSoyad)
                .ToList()
        };
        ViewData["Title"] = $"{odev.Title} - Teslimler";
        return View(model);
    }

    /// <summary>AJAX: teslimi notlandırır, JSON döner.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Notlandir([FromBody] NotlandirViewModel model)
    {
        if (model is null) // gövde geçerli JSON değilse model bağlanamaz
            return BadRequest(new { basarili = false, mesaj = "Geçersiz istek." });
        var teslim = await _uow.Submissions.Query()
            .Include(t => t.Assignment).ThenInclude(o => o.Course)
            .FirstOrDefaultAsync(t => t.Id == model.TeslimId);
        if (teslim is null)
            return NotFound(new { basarili = false, mesaj = "Teslim bulunamadı." });
        if (!TumDerslereErisim && teslim.Assignment.Course.TeacherId != AktifKullaniciId)
            return StatusCode(403, new { basarili = false, mesaj = "Bu teslimi notlandırma yetkiniz yok." });
        var geriBildirim = string.IsNullOrWhiteSpace(model.GeriBildirim) ? null : model.GeriBildirim.Trim();

        if (model.IadeEt)
        {
            // İade: puan verilmez, öğrenci neyi düzelteceğini geri bildirimden okur ve yeniden yükler
            if (geriBildirim is null)
                return BadRequest(new { basarili = false, mesaj = "İade ederken öğrencinin neyi düzelteceğini geri bildirime yazın." });
            teslim.Score = null;
            teslim.Status = SubmissionStatus.Returned;
        }
        else
        {
            if (!ModelState.IsValid || model.Puan is null || model.Puan < 0 || model.Puan > teslim.Assignment.MaxScore)
                return BadRequest(new { basarili = false, mesaj = $"Puan 0 ile {teslim.Assignment.MaxScore} arasında olmalıdır." });
            teslim.Score = model.Puan;
            teslim.Status = SubmissionStatus.Graded;
        }

        teslim.Feedback = geriBildirim;
        teslim.GradedAt = DateTime.Now;
        await _uow.SaveAsync();

        // SignalR: öğrenciye "notun verildi" veya "ödevin iade edildi" bildirimi, panel sayaçları yenilenir
        await _bildirim.TeslimDegerlendirildiAsync(teslim.StudentId, teslim.AssignmentId, teslim.Assignment.Title,
            model.IadeEt, teslim.Score, teslim.Assignment.MaxScore);

        return Json(new
        {
            basarili = true,
            mesaj = model.IadeEt ? "Teslim iade edildi. Öğrenci dosyasını yeniden yükleyebilir." : "Not kaydedildi.",
            durum = teslim.Status.ToString(),
            puan = teslim.Score,
            maksPuan = teslim.Assignment.MaxScore,
            geriBildirim = teslim.Feedback
        });
    }

    public async Task<IActionResult> Indir(int id)
    {
        var teslim = await _uow.Submissions.Query()
            .Include(t => t.Assignment).ThenInclude(o => o.Course)
            .Include(t => t.Student)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (teslim is null) return NotFound();
        if (!TumDerslereErisim && teslim.Assignment.Course.TeacherId != AktifKullaniciId) return Forbid();

        var yol = _dosya.TamYol(teslim.FilePath);
        if (yol is null || !System.IO.File.Exists(yol)) return NotFound();

        var ad = $"{teslim.Student.StudentNumber}_{teslim.Student.FullName}_{teslim.OriginalFileName}";
        return PhysicalFile(yol, "application/octet-stream", ad);
    }
}
