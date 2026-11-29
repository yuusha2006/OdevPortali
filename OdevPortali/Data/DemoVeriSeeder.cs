using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models.Entities;
using OdevPortali.Services;

namespace OdevPortali.Data;

/// <summary>
/// Tanıtım (demo) için zengin örnek veri: ek dersler, öğrenciler, ödevler ve
/// farklı durumlarda teslimler. Yalnızca bir kez çalışır (BSM302 dersi yoksa).
/// Tüm demo hesapların şifresi appsettings içindeki Seed:DemoSifre değeridir.
/// </summary>
public static class DemoVeriSeeder
{
    private const string IsaretDersKodu = "BSM302";

    public static async Task SeedAsync(AppDbContext db, IConfiguration config,
        IPasswordHasher<Kullanici> hasher, IDosyaService dosya)
    {
        if (await db.Dersler.AnyAsync(d => d.Kod == IsaretDersKodu)) return;

        var seed = config.GetSection("Seed");
        var sifre = seed["DemoSifre"] ?? "Demo123!";
        var rnd = new Random(2026); // her kurulumda aynı veriler oluşsun
        var simdi = DateTime.Now;

        Kullanici Olustur(string ad, string email, Rol rol, string? no = null)
        {
            var k = new Kullanici { AdSoyad = ad, Email = email, Rol = rol, OgrenciNo = no };
            k.SifreHash = hasher.HashPassword(k, sifre);
            return k;
        }

        // ---------- Kullanıcılar ----------
        var demoOgretmen = await db.Kullanicilar.FirstOrDefaultAsync(k => k.Rol == Rol.Ogretmen)
                           ?? Olustur("Demo Öğretmen", "ogretmen@odevportali.test", Rol.Ogretmen);
        var ikinciOgretmen = Olustur("Ayşe Kaya", "ayse.kaya@odevportali.test", Rol.Ogretmen);
        if (demoOgretmen.Id == 0) db.Kullanicilar.Add(demoOgretmen);
        db.Kullanicilar.Add(ikinciOgretmen);

        string[] adlar =
        {
            "Elif Yılmaz", "Mert Demir", "Zeynep Şahin", "Emre Çelik", "Selin Aydın",
            "Burak Öztürk", "İrem Arslan", "Can Doğan", "Ece Kılıç", "Kaan Aslan"
        };
        var ogrenciler = adlar.Select((ad, i) =>
        {
            var eposta = EpostaYap(ad);
            return Olustur(ad, eposta, Rol.Ogrenci, $"B2412{(i + 1):D5}");
        }).ToList();
        // Daha önce aynı e-postayla eklenmiş kullanıcı varsa atla
        var mevcutEpostalar = await db.Kullanicilar.Select(k => k.Email).ToListAsync();
        ogrenciler = ogrenciler.Where(o => !mevcutEpostalar.Contains(o.Email)).ToList();
        db.Kullanicilar.AddRange(ogrenciler);
        await db.SaveChangesAsync();

        var demoOgrenci = await db.Kullanicilar.FirstOrDefaultAsync(k => k.Rol == Rol.Ogrenci && k.OgrenciNo == "B000000000");
        var tumOgrenciler = demoOgrenci is null ? ogrenciler : ogrenciler.Prepend(demoOgrenci).ToList();

        // ---------- Dersler ----------
        var bsm301 = await db.Dersler.FirstOrDefaultAsync(d => d.Kod == "BSM301");
        var vt = new Ders { Kod = IsaretDersKodu, Ad = "Veritabanı Yönetim Sistemleri", Aciklama = "İlişkisel model, SQL ve normalizasyon.", OgretmenId = demoOgretmen.Id };
        var ndp = new Ders { Kod = "BSM205", Ad = "Nesneye Dayalı Programlama", Aciklama = "C# ile sınıflar, kalıtım ve arayüzler.", OgretmenId = ikinciOgretmen.Id };
        db.Dersler.AddRange(vt, ndp);
        await db.SaveChangesAsync();

        // ---------- Ders kayıtları ----------
        var kayitlar = new List<(Ders ders, List<Kullanici> ogr)>();
        void Kaydet(Ders d, IEnumerable<Kullanici> ogr)
        {
            var liste = ogr.ToList();
            kayitlar.Add((d, liste));
        }
        if (bsm301 is not null) Kaydet(bsm301, ogrenciler);          // demo öğrenci zaten kayıtlı
        Kaydet(vt, tumOgrenciler.Take(9));
        Kaydet(ndp, tumOgrenciler.Skip(3));

        var mevcutKayitlar = await db.DersKayitlari.Select(k => new { k.DersId, k.OgrenciId }).ToListAsync();
        foreach (var (ders, ogr) in kayitlar)
            foreach (var o in ogr)
                if (!mevcutKayitlar.Any(k => k.DersId == ders.Id && k.OgrenciId == o.Id))
                    db.DersKayitlari.Add(new DersKayit { DersId = ders.Id, OgrenciId = o.Id, OlusturmaTarihi = simdi.AddDays(-30) });

        // ---------- Ödevler ----------
        Odev Odev(Ders d, string baslik, string aciklama, int gunFarki, bool gecIzin = false) => new()
        {
            DersId = d.Id,
            Baslik = baslik,
            Aciklama = aciklama,
            YayinTarihi = simdi.Date.AddDays(gunFarki - 14).AddHours(10),
            TeslimTarihi = simdi.Date.AddDays(gunFarki).AddHours(23).AddMinutes(59),
            GecTeslimeIzin = gecIzin,
            OlusturmaTarihi = simdi.Date.AddDays(gunFarki - 14).AddHours(10)
        };

        var odevler = new List<Odev>
        {
            Odev(vt, "ER Diyagramı", "Kütüphane sistemi için varlık-ilişki diyagramını çizip PDF olarak yükleyiniz.", -20),
            Odev(vt, "SQL Sorguları", "Verilen şema üzerinde 15 sorguyu yazınız. JOIN ve GROUP BY kullanımı beklenmektedir.", -6, gecIzin: true),
            Odev(vt, "Normalizasyon Raporu", "Örnek tabloyu 3NF'ye kadar normalize edip her adımı açıklayınız.", 4),
            Odev(ndp, "Sınıf Tasarımı", "Banka hesabı senaryosu için sınıf diyagramı ve C# kodunu teslim ediniz.", -12),
            Odev(ndp, "Kalıtım ve Arayüzler", "Şekil hiyerarşisini abstract sınıf ve interface kullanarak kurunuz.", 2),
            Odev(ndp, "Dosya İşlemleri", "Öğrenci kayıtlarını JSON dosyasına yazıp okuyan bir konsol uygulaması geliştiriniz.", 12)
        };
        if (bsm301 is not null)
            odevler.Add(Odev(bsm301, "Bootstrap ile Sayfa Tasarımı", "Kişisel tanıtım sayfasını Bootstrap grid sistemiyle hazırlayınız.", -9, gecIzin: true));
        db.Odevler.AddRange(odevler);
        await db.SaveChangesAsync();

        // ---------- Teslimler ----------
        string[] olumluGeri = { "Çok iyi, eksiksiz bir çalışma.", "Temiz ve düzenli. Tebrikler.", "Güzel; açıklamalar biraz daha detaylı olabilirdi." };
        string[] zayifGeri = { "Bazı sorgular hatalı, tekrar gözden geçiriniz.", "Eksik bölümler var.", "Diyagramda ilişki türleri yanlış gösterilmiş." };

        foreach (var odev in odevler)
        {
            var ogr = kayitlar.First(k => k.ders.Id == odev.DersId).ogr;
            var suresiDolmus = odev.TeslimTarihi < simdi;
            // Süresi dolmuş ödevlerde öğrencilerin çoğu, açık ödevlerde yaklaşık yarısı teslim etmiş olsun
            var oran = suresiDolmus ? 0.85 : 0.45;

            foreach (var o in ogr)
            {
                if (rnd.NextDouble() > oran) continue;

                var gec = suresiDolmus && odev.GecTeslimeIzin && rnd.NextDouble() < 0.25;
                // Zamanında: yayından sonra, teslim tarihinden (açık ödevde bugünden) önceki son 6 gün içinde.
                // Geç: teslim tarihinden sonraki 2 gün içinde. Saatler 09:00-23:30 arası, yarım saatlik.
                var teslimTarihi = gec
                    ? RastgeleZaman(rnd, odev.TeslimTarihi, odev.TeslimTarihi.AddDays(2))
                    : RastgeleZaman(rnd,
                        Max(odev.YayinTarihi, Min(odev.TeslimTarihi, simdi).AddDays(-6)),
                        Min(odev.TeslimTarihi, simdi.AddHours(-1)));

                var t = new Teslim
                {
                    OdevId = odev.Id,
                    OgrenciId = o.Id,
                    TeslimTarihi = teslimTarihi,
                    OlusturmaTarihi = teslimTarihi,
                    GecTeslimMi = gec,
                    OrijinalDosyaAdi = $"{DosyaAdiYap(o.AdSoyad)}_{DosyaAdiYap(odev.Baslik)}.pdf",
                    DosyaYolu = await OrnekPdfYazAsync(dosya, $"{o.AdSoyad} - {odev.Baslik}"),
                    OgrenciNotu = rnd.NextDouble() < 0.3 ? "Hocam ek açıklamaları dosyanın sonuna ekledim." : null
                };

                // Süresi dolan ödevlerin çoğu notlandırılmış, birkaçı iade edilmiş olsun
                if (suresiDolmus && rnd.NextDouble() < 0.75)
                {
                    var iade = rnd.NextDouble() < 0.12;
                    var puan = iade ? rnd.Next(20, 50) : rnd.Next(55, 101);
                    t.Puan = iade ? null : puan; // iade edilen teslime puan verilmez
                    t.Durum = iade ? TeslimDurumu.IadeEdildi : TeslimDurumu.Notlandirildi;
                    t.GeriBildirim = puan >= 70 ? olumluGeri[rnd.Next(olumluGeri.Length)] : zayifGeri[rnd.Next(zayifGeri.Length)];
                    var notBasi = Max(teslimTarihi, odev.TeslimTarihi);
                    t.NotlandirmaTarihi = RastgeleZaman(rnd, notBasi, Min(notBasi.AddDays(3), simdi.AddHours(-1)));
                }
                db.Teslimler.Add(t);
            }
        }

        // ---------- Duyurular ----------
        db.Duyurular.AddRange(
            new Duyuru { Baslik = "SQL Sorguları ödevi için ek süre", Icerik = "Geç teslimler puan kesintisi olmadan kabul edilecektir.", DersId = vt.Id, YazarId = demoOgretmen.Id, OlusturmaTarihi = simdi.Date.AddDays(-5).AddHours(14).AddMinutes(30) },
            new Duyuru { Baslik = "Ara sınav tarihi", Icerik = "Ara sınav dersin ilk saatinde, laboratuvarda yapılacaktır.", DersId = ndp.Id, YazarId = ikinciOgretmen.Id, OlusturmaTarihi = simdi.Date.AddDays(-2).AddHours(11) });

        await db.SaveChangesAsync();
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

    /// <summary>
    /// [alt, ust] aralığında, saati 09:00-23:30 arasında ve dakikası :00 ya da :30 olan
    /// rastgele bir zaman seçer. Aralıkta uygun yarım saat yoksa ust'u yarım saate yuvarlar.
    /// </summary>
    private static DateTime RastgeleZaman(Random rnd, DateTime alt, DateTime ust)
    {
        var gunSayisi = Math.Max(0, (ust.Date - alt.Date).Days);
        for (var deneme = 0; deneme < 20; deneme++)
        {
            var aday = alt.Date.AddDays(rnd.Next(gunSayisi + 1))
                               .AddMinutes(9 * 60 + rnd.Next(30) * 30); // 30 dilim: 09:00 ... 23:30
            if (aday >= alt && aday <= ust) return aday;
        }
        return ust.Date.AddMinutes(Math.Floor(ust.TimeOfDay.TotalMinutes / 30) * 30);
    }

    private static string EpostaYap(string adSoyad) =>
        $"{Latinlestir(adSoyad).Replace(' ', '.')}@odevportali.test";

    private static string DosyaAdiYap(string metin) =>
        new string(Latinlestir(metin).Replace(' ', '_').Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());

    /// <summary>Türkçe karakterleri ASCII karşılıklarına çevirip küçük harfe dönüştürür.</summary>
    private static string Latinlestir(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
            sb.Append(c switch
            {
                'ç' or 'Ç' => 'c', 'ğ' or 'Ğ' => 'g', 'ı' or 'I' or 'İ' or 'i' => 'i',
                'ö' or 'Ö' => 'o', 'ş' or 'Ş' => 's', 'ü' or 'Ü' => 'u',
                _ => char.ToLowerInvariant(c)
            });
        return sb.ToString();
    }

    /// <summary>İndirilebilsin diye tek sayfalık küçük bir PDF yazar, göreli yolunu döner.</summary>
    private static async Task<string> OrnekPdfYazAsync(IDosyaService dosya, string baslik)
    {
        var goreli = $"teslimler/{Guid.NewGuid():N}.pdf";
        var tam = dosya.TamYol(goreli)!;
        Directory.CreateDirectory(Path.GetDirectoryName(tam)!);

        // PDF'in standart fontu Türkçe karakter içermediği için metin ASCII'ye çevrilir
        var metin = new string(baslik.Select(c => c switch
        {
            'ç' => 'c', 'Ç' => 'C', 'ğ' => 'g', 'Ğ' => 'G', 'ı' => 'i', 'İ' => 'I',
            'ö' => 'o', 'Ö' => 'O', 'ş' => 's', 'Ş' => 'S', 'ü' => 'u', 'Ü' => 'U',
            '(' or ')' or '\\' => ' ',
            _ => c < 128 ? c : '?'
        }).ToArray());

        var icerik = $"BT /F1 18 Tf 72 740 Td (Odev Portali - Ornek Teslim) Tj 0 -32 Td /F1 13 Tf ({metin}) Tj ET";
        var nesneler = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R >>",
            $"<< /Length {icerik.Length} >>\nstream\n{icerik}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
        };

        var sb = new StringBuilder("%PDF-1.4\n");
        var ofsetler = new List<int>();
        for (var i = 0; i < nesneler.Length; i++)
        {
            ofsetler.Add(sb.Length);
            sb.Append($"{i + 1} 0 obj\n{nesneler[i]}\nendobj\n");
        }
        var xref = sb.Length;
        sb.Append($"xref\n0 {nesneler.Length + 1}\n0000000000 65535 f \n");
        foreach (var o in ofsetler) sb.Append($"{o:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {nesneler.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");

        await File.WriteAllTextAsync(tam, sb.ToString(), Encoding.ASCII);
        return goreli;
    }
}
