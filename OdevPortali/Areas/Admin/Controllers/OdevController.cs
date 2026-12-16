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

[Authorize(Policy = Yetkiler.OdevYonet)]
public class OdevController : AdminBaseController
{
    private const string Klasor = "odevler";
    private const string EkIzinliUzantilar = ".pdf,.zip,.rar,.docx,.doc,.pptx,.txt,.png,.jpg";
    private const int EkMaksMB = 20;

    private readonly IUnitOfWork _uow;
    private readonly IDosyaService _dosya;
    private readonly IBildirimService _bildirim;

    public OdevController(IUnitOfWork uow, IDosyaService dosya, IBildirimService bildirim)
    {
        _uow = uow;
        _dosya = dosya;
        _bildirim = bildirim;
    }

    public async Task<IActionResult> Index(int? dersId, int sayfa = 1)
    {
        var ogretmenId = OgretmenFiltresi;
        var odevler = await _uow.Assignments.GetPagedAsync(sayfa, 10, q => q
            .Where(o => (ogretmenId == null || o.Course.TeacherId == ogretmenId) && (dersId == null || o.CourseId == dersId))
            .Include(o => o.Course).Include(o => o.Submissions)
            .Include(o => o.Classrooms).ThenInclude(ac => ac.Classroom)
            .OrderByDescending(o => o.DueDate).ThenBy(o => o.Id));

        ViewBag.Dersler = await DersSecenekleri(dersId);
        ViewBag.SeciliDers = dersId;
        ViewData["Title"] = "Ödevler";
        return View(odevler);
    }

    public async Task<IActionResult> Create(int? dersId)
    {
        var model = new OdevFormViewModel { DersId = dersId ?? 0 };
        await FormuHazirla(model);
        // Yeni ödevde varsayılan: dersin bütün sınıfları seçili
        model.SinifIdleri = model.DersSiniflari.Where(s => s.DersId == model.DersId).Select(s => s.SinifId).ToList();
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
            await FormuHazirla(model);
            ViewData["Title"] = "Yeni Ödev";
            return View("Form", model);
        }

        var odev = new Assignment();
        FormuEntityeAktar(model, odev);
        // Ödevin verildiği sınıflar OdevSiniflari tablosuna yazılır
        foreach (var sinifId in model.SinifIdleri.Distinct())
            odev.Classrooms.Add(new AssignmentClassroom { ClassroomId = sinifId });
        if (model.EkDosya is not null)
            odev.AttachmentPath = await _dosya.KaydetAsync(model.EkDosya, Klasor);

        await _uow.Assignments.AddAsync(odev);
        await _uow.SaveAsync();

        // SignalR: ödevin verildiği sınıflardaki öğrencilere "yeni ödev" bildirimi
        var ogrenciler = await _uow.Users.Query()
            .Where(u => u.IsActive && u.ClassroomId != null && model.SinifIdleri.Contains(u.ClassroomId.Value))
            .Select(u => u.Id).ToListAsync();
        var dersKodu = await _uow.Courses.Query().Where(d => d.Id == odev.CourseId).Select(d => d.Code).FirstAsync();
        await _bildirim.YeniOdevAsync(ogrenciler, odev.Id, odev.Title, dersKodu);

        Basari("Ödev yayınlandı.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var odev = await _uow.Assignments.GetDetailsAsync(id);
        if (odev is null) return NotFound();
        if (!YetkiliMi(odev)) return Forbid();

        var model = new OdevFormViewModel
        {
            Id = odev.Id,
            Baslik = odev.Title,
            Aciklama = odev.Description,
            DersId = odev.CourseId,
            TeslimTarihi = odev.DueDate,
            MaksPuan = odev.MaxScore,
            GecTeslimeIzin = odev.AllowLateSubmission,
            IzinliUzantilar = odev.AllowedExtensions,
            MaksDosyaBoyutuMB = odev.MaxFileSizeMB,
            MevcutEkDosyaYolu = odev.AttachmentPath,
            SinifIdleri = odev.Classrooms.Select(ac => ac.ClassroomId).ToList()
        };
        await FormuHazirla(model);
        ViewData["Title"] = "Ödevi Düzenle";
        return View("Form", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(EkMaksMB * 1024 * 1024 + 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, OdevFormViewModel model, bool ekDosyaSil = false)
    {
        var odev = await _uow.Assignments.GetDetailsAsync(id);
        if (odev is null) return NotFound();
        if (!YetkiliMi(odev)) return Forbid();

        model.Id = id;
        await Dogrula(model);
        if (!ModelState.IsValid)
        {
            model.MevcutEkDosyaYolu = odev.AttachmentPath;
            await FormuHazirla(model);
            ViewData["Title"] = "Ödevi Düzenle";
            return View("Form", model);
        }

        FormuEntityeAktar(model, odev);

        // Sınıf listesini formdaki seçimle eşitle (kaldırılan sınıfın öğrencileri ödevi artık görmez)
        var secilen = model.SinifIdleri.ToHashSet();
        foreach (var ac in odev.Classrooms.Where(ac => !secilen.Contains(ac.ClassroomId)).ToList())
            odev.Classrooms.Remove(ac);
        foreach (var sinifId in secilen.Where(s => odev.Classrooms.All(ac => ac.ClassroomId != s)))
            odev.Classrooms.Add(new AssignmentClassroom { ClassroomId = sinifId });

        if (model.EkDosya is not null || ekDosyaSil)
        {
            _dosya.Sil(odev.AttachmentPath);
            odev.AttachmentPath = model.EkDosya is null ? null : await _dosya.KaydetAsync(model.EkDosya, Klasor);
        }

        await _uow.SaveAsync();
        Basari("Ödev güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var odev = await _uow.Assignments.GetDetailsAsync(id);
        if (odev is null) return NotFound();
        if (!YetkiliMi(odev)) return Forbid();

        // Ödeve ait tüm dosyaları diskten de temizle
        _dosya.Sil(odev.AttachmentPath);
        foreach (var t in odev.Submissions) _dosya.Sil(t.FilePath);

        _uow.Assignments.Remove(odev);
        await _uow.SaveAsync();
        Basari("Ödev ve teslimleri silindi.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> EkDosya(int id)
    {
        var odev = await _uow.Assignments.GetDetailsAsync(id);
        if (odev is null || odev.AttachmentPath is null) return NotFound();
        if (!YetkiliMi(odev)) return Forbid();

        var yol = _dosya.TamYol(odev.AttachmentPath);
        if (yol is null || !System.IO.File.Exists(yol)) return NotFound();
        return PhysicalFile(yol, "application/octet-stream", $"{odev.Title}{Path.GetExtension(yol)}");
    }

    // ---------- Yardımcılar ----------

    private bool YetkiliMi(Assignment odev) => TumDerslereErisim || odev.Course.TeacherId == AktifKullaniciId;

    private async Task Dogrula(OdevFormViewModel model)
    {
        var dersYetkili = await _uow.Courses.AnyAsync(d => d.Id == model.DersId && (TumDerslereErisim || d.TeacherId == AktifKullaniciId));
        if (!dersYetkili)
            ModelState.AddModelError(nameof(model.DersId), "Geçerli bir ders seçiniz.");

        // Ödev yalnızca dersin açık olduğu sınıflara verilebilir; en az bir sınıf seçilmeli
        var dersinSiniflari = await _uow.Courses.Query().Where(d => d.Id == model.DersId)
            .SelectMany(d => d.Classrooms.Select(cc => cc.ClassroomId)).ToListAsync();
        model.SinifIdleri = model.SinifIdleri.Where(dersinSiniflari.Contains).Distinct().ToList();
        if (dersYetkili && model.SinifIdleri.Count == 0)
            ModelState.AddModelError(nameof(model.SinifIdleri),
                dersinSiniflari.Count == 0
                    ? "Bu ders henüz bir sınıfa açılmamış. Önce dersi düzenleyip sınıf seçin."
                    : "Ödevin verileceği en az bir sınıf seçiniz.");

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

    private static void FormuEntityeAktar(OdevFormViewModel m, Assignment o)
    {
        o.Title = m.Baslik.Trim();
        o.Description = m.Aciklama;
        o.CourseId = m.DersId;
        o.DueDate = m.TeslimTarihi;
        o.MaxScore = m.MaksPuan;
        o.AllowLateSubmission = m.GecTeslimeIzin;
        o.AllowedExtensions = m.IzinliUzantilar;
        o.MaxFileSizeMB = m.MaksDosyaBoyutuMB;
    }

    /// <summary>Formdaki ders listesi ve her dersin sınıfları (sınıf kutucukları ders seçimine göre değişir).</summary>
    private async Task FormuHazirla(OdevFormViewModel model)
    {
        model.Dersler = await DersSecenekleri(model.DersId);
        model.DersSiniflari = (await _uow.Courses.Query()
                .Where(d => TumDerslereErisim || d.TeacherId == AktifKullaniciId)
                .SelectMany(d => d.Classrooms.Select(cc => new { d.Id, cc.ClassroomId, cc.Classroom.Name }))
                .ToListAsync())
            .OrderBy(x => x.Name)
            .Select(x => new DersSinifSecenegi(x.Id, x.ClassroomId, x.Name))
            .ToList();
    }

    private async Task<List<SelectListItem>> DersSecenekleri(int? secili) =>
        await _uow.Courses.Query()
            .Where(d => TumDerslereErisim || d.TeacherId == AktifKullaniciId)
            .OrderBy(d => d.Code)
            .Select(d => new SelectListItem($"{d.Code} - {d.Name}", d.Id.ToString(), d.Id == secili))
            .ToListAsync();
}
