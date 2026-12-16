using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Extensions;
using OdevPortali.Models.Entities;
using OdevPortali.Models.ViewModels;
using OdevPortali.Repositories.Abstract;
using OdevPortali.Services;

namespace OdevPortali.Controllers;

/// <summary>Genel arayüzde öğrenciye ait sayfalar.</summary>
[Authorize(Policy = "OgrenciPolicy")]
public class OgrenciController : Controller
{
    private const string TeslimKlasoru = "teslimler";

    private readonly IUnitOfWork _uow;
    private readonly IDosyaService _dosya;
    private readonly IBildirimService _bildirim;

    public OgrenciController(IUnitOfWork uow, IDosyaService dosya, IBildirimService bildirim)
    {
        _uow = uow;
        _dosya = dosya;
        _bildirim = bildirim;
    }

    private int OgrenciId => User.GetUserId();

    // ---------- Derslerim ----------

    public async Task<IActionResult> Derslerim()
    {
        var dersler = await _uow.Courses.Query()
            .Where(d => d.Enrollments.Any(k => k.StudentId == OgrenciId))
            .Include(d => d.Teacher)
            .OrderBy(d => d.Code)
            .Select(d => new OgrenciDersItem
            {
                Ders = d,
                OdevSayisi = d.Assignments.Count(o => o.PublishedAt <= DateTime.Now),
                TeslimSayisi = d.Assignments.SelectMany(o => o.Submissions).Count(t => t.StudentId == OgrenciId)
            })
            .ToListAsync();
        return View(dersler);
    }

    /// <summary>Öğretmenin paylaştığı ders koduyla derse katılma (Google Classroom'daki sınıf kodu gibi).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DerseKatil(string kod)
    {
        kod = (kod ?? "").Trim().ToUpperInvariant();
        var ders = await _uow.Courses.FirstOrDefaultAsync(d => d.Code == kod);

        if (ders is null || !ders.IsActive)
            TempData["Hata"] = "Bu koda sahip aktif bir ders bulunamadı.";
        else if (await _uow.Enrollments.AnyAsync(k => k.CourseId == ders.Id && k.StudentId == OgrenciId))
            TempData["Hata"] = "Bu derse zaten kayıtlısınız.";
        else
        {
            await _uow.Enrollments.AddAsync(new Enrollment { CourseId = ders.Id, StudentId = OgrenciId });
            await _uow.SaveAsync();
            TempData["Basari"] = $"{ders.Code} - {ders.Name} dersine katıldınız.";
        }
        return RedirectToAction(nameof(Derslerim));
    }

    // ---------- Ödevlerim ----------

    public async Task<IActionResult> Odevler(string filtre = "hepsi", int? dersId = null)
    {
        var liste = (await _uow.Assignments.GetStudentAssignmentsAsync(OgrenciId))
            .Where(o => dersId == null || o.CourseId == dersId)
            .Select(o => new OgrenciOdevItem { Odev = o, Teslim = o.Submissions.FirstOrDefault() })
            .ToList();

        liste = filtre switch
        {
            "bekleyen" => liste.Where(x => x.Durum is OgrenciOdevDurumu.TeslimEdilmedi or OgrenciOdevDurumu.IadeEdildi).ToList(),
            "teslim" => liste.Where(x => x.Durum is OgrenciOdevDurumu.TeslimEdildi or OgrenciOdevDurumu.Notlandirildi).ToList(),
            "kacan" => liste.Where(x => x.Durum == OgrenciOdevDurumu.SuresiDoldu).ToList(),
            _ => liste
        };

        return View(new OgrenciOdevlerViewModel { Odevler = liste, Filtre = filtre });
    }

    // ---------- Notlarım ----------

    /// <summary>Öğrencinin tüm derslerdeki ödevleri, puanları ve ders/genel ortalamaları.</summary>
    public async Task<IActionResult> Notlarim()
    {
        var odevler = await _uow.Assignments.GetStudentAssignmentsAsync(OgrenciId);
        var model = new NotlarimViewModel
        {
            Dersler = odevler
                .GroupBy(o => o.CourseId)
                .OrderBy(g => g.First().Course.Code)
                .Select(g => new DersNotlariItem
                {
                    Ders = g.First().Course,
                    Odevler = g.OrderBy(o => o.DueDate)
                               .Select(o => new OgrenciOdevItem { Odev = o, Teslim = o.Submissions.FirstOrDefault() })
                               .ToList()
                })
                .ToList()
        };
        return View(model);
    }

    public async Task<IActionResult> Odev(int id)
    {
        var item = await OdevGetir(id);
        if (item is null) return NotFound();
        return View(item);
    }

    /// <summary>AJAX: dosya yükleme (XMLHttpRequest + FormData ile ilerleme çubuklu). JSON döner.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(105 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 105 * 1024 * 1024)]
    public async Task<IActionResult> TeslimYukle([FromForm] TeslimYukleViewModel model)
    {
        var item = await OdevGetir(model.OdevId);
        if (item is null)
            return NotFound(new { basarili = false, mesaj = "Ödev bulunamadı." });

        var odev = item.Odev;
        if (!item.YuklemeYapilabilir)
        {
            var neden = item.Teslim?.Status == SubmissionStatus.Graded
                ? "Notlandırılmış teslim değiştirilemez."
                : "Teslim süresi doldu.";
            return BadRequest(new { basarili = false, mesaj = neden });
        }

        if (model.Dosya is null || model.Dosya.Length == 0)
            return BadRequest(new { basarili = false, mesaj = "Lütfen bir dosya seçin." });
        if (!_dosya.UzantiGecerli(model.Dosya.FileName, odev.AllowedExtensions))
            return BadRequest(new { basarili = false, mesaj = $"Bu dosya türü kabul edilmiyor. İzin verilenler: {odev.AllowedExtensions}" });
        if (model.Dosya.Length > odev.MaxFileSizeMB * 1024L * 1024)
            return BadRequest(new { basarili = false, mesaj = $"Dosya en fazla {odev.MaxFileSizeMB} MB olabilir." });

        var yeniYol = await _dosya.KaydetAsync(model.Dosya, TeslimKlasoru);
        var simdi = DateTime.Now;
        var orijinalAd = Path.GetFileName(model.Dosya.FileName);
        if (orijinalAd.Length > 260) orijinalAd = orijinalAd[^260..];

        var teslim = item.Teslim is null ? null : await _uow.Submissions.GetByIdAsync(item.Teslim.Id);
        // İadeden sonra yüklenen dosya "geç" sayılmaz: gecikme bilgisi ilk teslimdeki gibi kalır
        var iadeSonrasi = teslim?.Status == SubmissionStatus.Returned;
        if (teslim is null)
        {
            teslim = new Submission { AssignmentId = odev.Id, StudentId = OgrenciId };
            await _uow.Submissions.AddAsync(teslim);
        }
        else
        {
            _dosya.Sil(teslim.FilePath); // eski dosyayı değiştir
        }

        teslim.FilePath = yeniYol;
        teslim.OriginalFileName = orijinalAd;
        teslim.StudentNote = string.IsNullOrWhiteSpace(model.OgrenciNotu) ? null : model.OgrenciNotu.Trim();
        teslim.SubmittedAt = simdi;
        if (!iadeSonrasi)
            teslim.IsLate = simdi > odev.DueDate;
        teslim.Status = SubmissionStatus.Pending;
        await _uow.SaveAsync();

        // SignalR: dersin öğretmeninin paneline anlık "yeni teslim" bildirimi, genel bakış sayaçları yenilenir
        await _bildirim.YeniTeslimAsync(odev.Course.TeacherId, teslim.Id, odev.Id, odev.Title,
            User.GetAdSoyad(), teslim.IsLate, yenidenYukleme: item.Teslim is not null);

        return Json(new
        {
            basarili = true,
            mesaj = teslim.IsLate ? "Ödeviniz geç teslim olarak kaydedildi." : "Ödeviniz başarıyla teslim edildi.",
            dosyaAdi = teslim.OriginalFileName,
            tarih = teslim.SubmittedAt.ToString("dd.MM.yyyy HH:mm"),
            gec = teslim.IsLate
        });
    }

    public async Task<IActionResult> EkDosya(int id)
    {
        var item = await OdevGetir(id);
        if (item?.Odev.AttachmentPath is null) return NotFound();
        return DosyaDondur(item.Odev.AttachmentPath, $"{item.Odev.Title}{Path.GetExtension(item.Odev.AttachmentPath)}");
    }

    public async Task<IActionResult> TeslimIndir(int id)
    {
        var teslim = await _uow.Submissions.FirstOrDefaultAsync(t => t.Id == id && t.StudentId == OgrenciId);
        if (teslim is null) return NotFound();
        return DosyaDondur(teslim.FilePath, teslim.OriginalFileName);
    }

    // ---------- Yardımcılar ----------

    /// <summary>Öğrencinin kayıtlı olduğu derse ait, yayınlanmış ödevi ve öğrencinin teslimini getirir.</summary>
    private async Task<OgrenciOdevItem?> OdevGetir(int odevId)
    {
        var odev = await _uow.Assignments.Query()
            .Include(o => o.Course).ThenInclude(d => d.Teacher)
            .Include(o => o.Submissions.Where(t => t.StudentId == OgrenciId))
            .FirstOrDefaultAsync(o => o.Id == odevId
                                      && o.PublishedAt <= DateTime.Now
                                      && o.Course.Enrollments.Any(k => k.StudentId == OgrenciId));
        return odev is null ? null : new OgrenciOdevItem { Odev = odev, Teslim = odev.Submissions.FirstOrDefault() };
    }

    private IActionResult DosyaDondur(string goreliYol, string indirmeAdi)
    {
        var yol = _dosya.TamYol(goreliYol);
        if (yol is null || !System.IO.File.Exists(yol)) return NotFound();
        return PhysicalFile(yol, "application/octet-stream", indirmeAdi);
    }
}
