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

    public OgrenciController(IUnitOfWork uow, IDosyaService dosya)
    {
        _uow = uow;
        _dosya = dosya;
    }

    private int OgrenciId => User.GetUserId();

    // ---------- Derslerim ----------

    public async Task<IActionResult> Derslerim()
    {
        var dersler = await _uow.Dersler.Query()
            .Where(d => d.Kayitlar.Any(k => k.OgrenciId == OgrenciId))
            .Include(d => d.Ogretmen)
            .OrderBy(d => d.Kod)
            .Select(d => new OgrenciDersItem
            {
                Ders = d,
                OdevSayisi = d.Odevler.Count(o => o.YayinTarihi <= DateTime.Now),
                TeslimSayisi = d.Odevler.SelectMany(o => o.Teslimler).Count(t => t.OgrenciId == OgrenciId)
            })
            .ToListAsync();
        return View(dersler);
    }

    /// <summary>Öğretmenin paylaştığı ders koduyla derse katılma (Google Classroom'daki sınıf kodu gibi).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DerseKatil(string kod)
    {
        kod = (kod ?? "").Trim().ToUpperInvariant();
        var ders = await _uow.Dersler.FirstOrDefaultAsync(d => d.Kod == kod);

        if (ders is null || !ders.AktifMi)
            TempData["Hata"] = "Bu koda sahip aktif bir ders bulunamadı.";
        else if (await _uow.DersKayitlari.AnyAsync(k => k.DersId == ders.Id && k.OgrenciId == OgrenciId))
            TempData["Hata"] = "Bu derse zaten kayıtlısınız.";
        else
        {
            await _uow.DersKayitlari.AddAsync(new DersKayit { DersId = ders.Id, OgrenciId = OgrenciId });
            await _uow.SaveAsync();
            TempData["Basari"] = $"{ders.Kod} - {ders.Ad} dersine katıldınız.";
        }
        return RedirectToAction(nameof(Derslerim));
    }

    // ---------- Ödevlerim ----------

    public async Task<IActionResult> Odevler(string filtre = "hepsi", int? dersId = null)
    {
        var liste = (await _uow.Odevler.GetOgrenciOdevleriAsync(OgrenciId))
            .Where(o => dersId == null || o.DersId == dersId)
            .Select(o => new OgrenciOdevItem { Odev = o, Teslim = o.Teslimler.FirstOrDefault() })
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
        var odevler = await _uow.Odevler.GetOgrenciOdevleriAsync(OgrenciId);
        var model = new NotlarimViewModel
        {
            Dersler = odevler
                .GroupBy(o => o.DersId)
                .OrderBy(g => g.First().Ders.Kod)
                .Select(g => new DersNotlariItem
                {
                    Ders = g.First().Ders,
                    Odevler = g.OrderBy(o => o.TeslimTarihi)
                               .Select(o => new OgrenciOdevItem { Odev = o, Teslim = o.Teslimler.FirstOrDefault() })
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
            var neden = item.Teslim?.Durum == TeslimDurumu.Notlandirildi
                ? "Notlandırılmış teslim değiştirilemez."
                : "Teslim süresi doldu.";
            return BadRequest(new { basarili = false, mesaj = neden });
        }

        if (model.Dosya is null || model.Dosya.Length == 0)
            return BadRequest(new { basarili = false, mesaj = "Lütfen bir dosya seçin." });
        if (!_dosya.UzantiGecerli(model.Dosya.FileName, odev.IzinliUzantilar))
            return BadRequest(new { basarili = false, mesaj = $"Bu dosya türü kabul edilmiyor. İzin verilenler: {odev.IzinliUzantilar}" });
        if (model.Dosya.Length > odev.MaksDosyaBoyutuMB * 1024L * 1024)
            return BadRequest(new { basarili = false, mesaj = $"Dosya en fazla {odev.MaksDosyaBoyutuMB} MB olabilir." });

        var yeniYol = await _dosya.KaydetAsync(model.Dosya, TeslimKlasoru);
        var simdi = DateTime.Now;
        var orijinalAd = Path.GetFileName(model.Dosya.FileName);
        if (orijinalAd.Length > 260) orijinalAd = orijinalAd[^260..];

        var teslim = item.Teslim is null ? null : await _uow.Teslimler.GetByIdAsync(item.Teslim.Id);
        // İadeden sonra yüklenen dosya "geç" sayılmaz: gecikme bilgisi ilk teslimdeki gibi kalır
        var iadeSonrasi = teslim?.Durum == TeslimDurumu.IadeEdildi;
        if (teslim is null)
        {
            teslim = new Teslim { OdevId = odev.Id, OgrenciId = OgrenciId };
            await _uow.Teslimler.AddAsync(teslim);
        }
        else
        {
            _dosya.Sil(teslim.DosyaYolu); // eski dosyayı değiştir
        }

        teslim.DosyaYolu = yeniYol;
        teslim.OrijinalDosyaAdi = orijinalAd;
        teslim.OgrenciNotu = string.IsNullOrWhiteSpace(model.OgrenciNotu) ? null : model.OgrenciNotu.Trim();
        teslim.TeslimTarihi = simdi;
        if (!iadeSonrasi)
            teslim.GecTeslimMi = simdi > odev.TeslimTarihi;
        teslim.Durum = TeslimDurumu.Bekliyor;
        await _uow.SaveAsync();

        return Json(new
        {
            basarili = true,
            mesaj = teslim.GecTeslimMi ? "Ödeviniz geç teslim olarak kaydedildi." : "Ödeviniz başarıyla teslim edildi.",
            dosyaAdi = teslim.OrijinalDosyaAdi,
            tarih = teslim.TeslimTarihi.ToString("dd.MM.yyyy HH:mm"),
            gec = teslim.GecTeslimMi
        });
    }

    public async Task<IActionResult> EkDosya(int id)
    {
        var item = await OdevGetir(id);
        if (item?.Odev.EkDosyaYolu is null) return NotFound();
        return DosyaDondur(item.Odev.EkDosyaYolu, $"{item.Odev.Baslik}{Path.GetExtension(item.Odev.EkDosyaYolu)}");
    }

    public async Task<IActionResult> TeslimIndir(int id)
    {
        var teslim = await _uow.Teslimler.FirstOrDefaultAsync(t => t.Id == id && t.OgrenciId == OgrenciId);
        if (teslim is null) return NotFound();
        return DosyaDondur(teslim.DosyaYolu, teslim.OrijinalDosyaAdi);
    }

    // ---------- Yardımcılar ----------

    /// <summary>Öğrencinin kayıtlı olduğu derse ait, yayınlanmış ödevi ve öğrencinin teslimini getirir.</summary>
    private async Task<OgrenciOdevItem?> OdevGetir(int odevId)
    {
        var odev = await _uow.Odevler.Query()
            .Include(o => o.Ders).ThenInclude(d => d.Ogretmen)
            .Include(o => o.Teslimler.Where(t => t.OgrenciId == OgrenciId))
            .FirstOrDefaultAsync(o => o.Id == odevId
                                      && o.YayinTarihi <= DateTime.Now
                                      && o.Ders.Kayitlar.Any(k => k.OgrenciId == OgrenciId));
        return odev is null ? null : new OgrenciOdevItem { Odev = odev, Teslim = odev.Teslimler.FirstOrDefault() };
    }

    private IActionResult DosyaDondur(string goreliYol, string indirmeAdi)
    {
        var yol = _dosya.TamYol(goreliYol);
        if (yol is null || !System.IO.File.Exists(yol)) return NotFound();
        return PhysicalFile(yol, "application/octet-stream", indirmeAdi);
    }
}
