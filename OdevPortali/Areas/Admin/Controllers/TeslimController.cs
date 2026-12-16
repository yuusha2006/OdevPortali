using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    /// <summary>Ödev bazında teslim özetleri.</summary>
    public async Task<IActionResult> Index(int sayfa = 1)
    {
        var tumDersler = TumDerslereErisim;
        var benimId = AktifKullaniciId;
        var odevler = await _uow.Assignments.GetPagedAsync(sayfa, 10, q => q
            .Where(o => tumDersler || o.Course.TeacherId == benimId)
            .Include(o => o.Course).ThenInclude(d => d.Enrollments)
            .Include(o => o.Submissions)
            .OrderByDescending(o => o.DueDate).ThenBy(o => o.Id));
        ViewData["Title"] = "Teslimler";
        return View(odevler);
    }

    /// <summary>Tek bir ödevin teslimleri + teslim etmeyen öğrenciler.</summary>
    public async Task<IActionResult> Odev(int id)
    {
        var odev = await _uow.Assignments.Query()
            .Include(o => o.Course).ThenInclude(d => d.Enrollments).ThenInclude(k => k.Student)
            .Include(o => o.Submissions)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (odev is null) return NotFound();
        if (!TumDerslereErisim && odev.Course.TeacherId != AktifKullaniciId) return Forbid();

        var model = new OdevTeslimleriViewModel
        {
            Odev = odev,
            Satirlar = odev.Course.Enrollments
                .Select(k => new TeslimSatiri
                {
                    OgrenciId = k.StudentId,
                    AdSoyad = k.Student.FullName,
                    OgrenciNo = k.Student.StudentNumber,
                    Teslim = odev.Submissions.FirstOrDefault(t => t.StudentId == k.StudentId)
                })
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
