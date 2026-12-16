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
        UserManager<AppUser> userManager, IDosyaService dosya)
    {
        if (await db.Courses.AnyAsync(d => d.Code == IsaretDersKodu)) return;

        var seed = config.GetSection("Seed");
        var sifre = seed["DemoSifre"] ?? "Demo123!";
        var rnd = new Random(2026); // her kurulumda aynı veriler oluşsun
        var simdi = DateTime.Now;

        Task<AppUser> Olustur(string ad, string email, Role rol, string? no = null, int? sinifId = null) =>
            DbSeeder.KullaniciOlusturAsync(userManager, ad, email, rol, sifre, no, sinifId);

        // ---------- Sınıflar ----------
        // 2-A temel veride oluşturulur; 2-B burada eklenir. Öğrenciler iki sınıfa bölünür.
        var sinifA = await db.Classrooms.FirstOrDefaultAsync(s => s.Name == DbSeeder.VarsayilanSinif)
                     ?? db.Classrooms.Add(new Classroom { Name = DbSeeder.VarsayilanSinif, Description = "2. sınıf, A şubesi" }).Entity;
        var sinifB = await db.Classrooms.FirstOrDefaultAsync(s => s.Name == "Bilgisayar Müh. 2-B")
                     ?? db.Classrooms.Add(new Classroom { Name = "Bilgisayar Müh. 2-B", Description = "2. sınıf, B şubesi" }).Entity;
        await db.SaveChangesAsync();

        // ---------- Kullanıcılar ----------
        var demoOgretmen = (await userManager.GetUsersInRoleAsync(nameof(Role.Teacher))).OrderBy(k => k.Id).FirstOrDefault()
                           ?? await Olustur("Demo Öğretmen", "ogretmen@odevportali.test", Role.Teacher);
        var ikinciOgretmen = await userManager.FindByEmailAsync("ayse.kaya@odevportali.test")
                             ?? await Olustur("Ayşe Kaya", "ayse.kaya@odevportali.test", Role.Teacher);

        string[] adlar =
        {
            "Elif Yılmaz", "Mert Demir", "Zeynep Şahin", "Emre Çelik", "Selin Aydın",
            "Burak Öztürk", "İrem Arslan", "Can Doğan", "Ece Kılıç", "Kaan Aslan"
        };
        var ogrenciler = new List<AppUser>();
        for (var i = 0; i < adlar.Length; i++)
        {
            // Daha önce aynı e-postayla eklenmiş kullanıcı varsa atla
            var eposta = EpostaYap(adlar[i]);
            if (await userManager.FindByEmailAsync(eposta) is not null) continue;
            // İlk 5 öğrenci 2-A'ya (demo öğrenciyle birlikte), son 5 öğrenci 2-B'ye
            ogrenciler.Add(await Olustur(adlar[i], eposta, Role.Student, $"B2412{(i + 1):D5}", i < 5 ? sinifA.Id : sinifB.Id));
        }

        // ---------- Dersler ve açık oldukları sınıflar ----------
        // BSM301 her iki sınıfa, BSM302 yalnızca 2-A'ya, BSM205 yalnızca 2-B'ye açılır
        var bsm301 = await db.Courses.Include(d => d.Classrooms).FirstOrDefaultAsync(d => d.Code == "BSM301");
        var vt = new Course { Code = IsaretDersKodu, Name = "Veritabanı Yönetim Sistemleri", Description = "İlişkisel model, SQL ve normalizasyon.", TeacherId = demoOgretmen.Id };
        var ndp = new Course { Code = "BSM205", Name = "Nesneye Dayalı Programlama", Description = "C# ile sınıflar, kalıtım ve arayüzler.", TeacherId = ikinciOgretmen.Id };
        vt.Classrooms.Add(new CourseClassroom { ClassroomId = sinifA.Id });
        ndp.Classrooms.Add(new CourseClassroom { ClassroomId = sinifB.Id });
        if (bsm301 is not null)
            foreach (var s in new[] { sinifA, sinifB })
                if (bsm301.Classrooms.All(cc => cc.ClassroomId != s.Id))
                    bsm301.Classrooms.Add(new CourseClassroom { ClassroomId = s.Id });
        db.Courses.AddRange(vt, ndp);
        await db.SaveChangesAsync();

        // Sınıf -> öğrenciler (teslim üretirken ödevin sınıflarındaki öğrenciler kullanılır)
        var sinifOgrencileri = await db.Users.Where(u => u.ClassroomId != null)
            .GroupBy(u => u.ClassroomId!.Value)
            .ToDictionaryAsync(g => g.Key, g => g.ToList());

        // ---------- Ödevler ----------
        // Ödev verilmezse dersin bütün sınıflarına verilir; siniflar ile yalnızca bazı sınıflara verilebilir
        Assignment Odev(Course d, string baslik, string aciklama, int gunFarki, bool gecIzin = false, params Classroom[] siniflar)
        {
            var o = new Assignment
            {
                CourseId = d.Id,
                Title = baslik,
                Description = aciklama,
                PublishedAt = simdi.Date.AddDays(gunFarki - 14).AddHours(10),
                DueDate = simdi.Date.AddDays(gunFarki).AddHours(23).AddMinutes(59),
                AllowLateSubmission = gecIzin,
                CreatedAt = simdi.Date.AddDays(gunFarki - 14).AddHours(10)
            };
            var hedef = siniflar.Length > 0 ? siniflar.Select(s => s.Id) : d.Classrooms.Select(cc => cc.ClassroomId);
            foreach (var sinifId in hedef)
                o.Classrooms.Add(new AssignmentClassroom { ClassroomId = sinifId });
            return o;
        }

        var odevler = new List<Assignment>
        {
            Odev(vt, "ER Diyagramı", "Kütüphane sistemi için varlık-ilişki diyagramını çizip PDF olarak yükleyiniz.", -20),
            Odev(vt, "SQL Sorguları", "Verilen şema üzerinde 15 sorguyu yazınız. JOIN ve GROUP BY kullanımı beklenmektedir.", -6, gecIzin: true),
            Odev(vt, "Normalizasyon Raporu", "Örnek tabloyu 3NF'ye kadar normalize edip her adımı açıklayınız.", 4),
            Odev(ndp, "Sınıf Tasarımı", "Banka hesabı senaryosu için sınıf diyagramı ve C# kodunu teslim ediniz.", -12),
            Odev(ndp, "Kalıtım ve Arayüzler", "Şekil hiyerarşisini abstract sınıf ve interface kullanarak kurunuz.", 2),
            Odev(ndp, "Dosya İşlemleri", "Öğrenci kayıtlarını JSON dosyasına yazıp okuyan bir konsol uygulaması geliştiriniz.", 12)
        };
        if (bsm301 is not null)
        {
            // BSM301 iki sınıfa açık: bir ödev ikisine birden, bir ödev yalnızca 2-B'ye verilir
            // (temel verideki "MVC Giriş Ödevi" yalnızca 2-A'dadır)
            odevler.Add(Odev(bsm301, "Bootstrap ile Sayfa Tasarımı", "Kişisel tanıtım sayfasını Bootstrap grid sistemiyle hazırlayınız.", -9, gecIzin: true));
            odevler.Add(Odev(bsm301, "Responsive Menü", "Mobilde açılır, masaüstünde yatay duran bir menü hazırlayınız.", -3, false, sinifB));
        }
        db.Assignments.AddRange(odevler);
        await db.SaveChangesAsync();

        // ---------- Teslimler ----------
        string[] olumluGeri = { "Çok iyi, eksiksiz bir çalışma.", "Temiz ve düzenli. Tebrikler.", "Güzel; açıklamalar biraz daha detaylı olabilirdi." };
        string[] zayifGeri = { "Bazı sorgular hatalı, tekrar gözden geçiriniz.", "Eksik bölümler var.", "Diyagramda ilişki türleri yanlış gösterilmiş." };

        foreach (var odev in odevler)
        {
            // Ödevden yalnızca ödevin verildiği sınıflardaki öğrenciler sorumludur
            var ogr = odev.Classrooms.SelectMany(ac => sinifOgrencileri.GetValueOrDefault(ac.ClassroomId) ?? new List<AppUser>()).ToList();
            var suresiDolmus = odev.DueDate < simdi;
            // Süresi dolmuş ödevlerde öğrencilerin çoğu, açık ödevlerde yaklaşık yarısı teslim etmiş olsun
            var oran = suresiDolmus ? 0.85 : 0.45;

            foreach (var o in ogr)
            {
                if (rnd.NextDouble() > oran) continue;

                var gec = suresiDolmus && odev.AllowLateSubmission && rnd.NextDouble() < 0.25;
                // Zamanında: yayından sonra, teslim tarihinden (açık ödevde bugünden) önceki son 6 gün içinde.
                // Geç: teslim tarihinden sonraki 2 gün içinde. Saatler 09:00-23:30 arası, yarım saatlik.
                var teslimTarihi = gec
                    ? RastgeleZaman(rnd, odev.DueDate, odev.DueDate.AddDays(2))
                    : RastgeleZaman(rnd,
                        Max(odev.PublishedAt, Min(odev.DueDate, simdi).AddDays(-6)),
                        Min(odev.DueDate, simdi.AddHours(-1)));

                var t = new Submission
                {
                    AssignmentId = odev.Id,
                    StudentId = o.Id,
                    SubmittedAt = teslimTarihi,
                    CreatedAt = teslimTarihi,
                    IsLate = gec,
                    OriginalFileName = $"{DosyaAdiYap(o.FullName)}_{DosyaAdiYap(odev.Title)}.pdf",
                    FilePath = await OrnekPdfYazAsync(dosya, $"{o.FullName} - {odev.Title}"),
                    StudentNote = rnd.NextDouble() < 0.3 ? "Hocam ek açıklamaları dosyanın sonuna ekledim." : null
                };

                // Süresi dolan ödevlerin çoğu notlandırılmış, birkaçı iade edilmiş olsun
                if (suresiDolmus && rnd.NextDouble() < 0.75)
                {
                    var iade = rnd.NextDouble() < 0.12;
                    var puan = iade ? rnd.Next(20, 50) : rnd.Next(55, 101);
                    t.Score = iade ? null : puan; // iade edilen teslime puan verilmez
                    t.Status = iade ? SubmissionStatus.Returned : SubmissionStatus.Graded;
                    t.Feedback = puan >= 70 ? olumluGeri[rnd.Next(olumluGeri.Length)] : zayifGeri[rnd.Next(zayifGeri.Length)];
                    var notBasi = Max(teslimTarihi, odev.DueDate);
                    t.GradedAt = RastgeleZaman(rnd, notBasi, Min(notBasi.AddDays(3), simdi.AddHours(-1)));
                }
                db.Submissions.Add(t);
            }
        }

        // ---------- Duyurular ----------
        db.Announcements.AddRange(
            new Announcement { Title = "SQL Sorguları ödevi için ek süre", Content = "Geç teslimler puan kesintisi olmadan kabul edilecektir.", CourseId = vt.Id, AuthorId = demoOgretmen.Id, CreatedAt = simdi.Date.AddDays(-5).AddHours(14).AddMinutes(30) },
            new Announcement { Title = "Ara sınav tarihi", Content = "Ara sınav dersin ilk saatinde, laboratuvarda yapılacaktır.", CourseId = ndp.Id, AuthorId = ikinciOgretmen.Id, CreatedAt = simdi.Date.AddDays(-2).AddHours(11) });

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
