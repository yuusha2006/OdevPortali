using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models.Entities;
using OdevPortali.Services;

namespace OdevPortali.Data;

/// <summary>
/// Uygulama ilk açıldığında bekleyen migration'ları uygular ve
/// veritabanı boşsa temel verileri, ardından tanıtım verilerini ekler.
/// Demo hesap bilgileri appsettings.Development.json içindeki "Seed" bölümündedir.
/// </summary>
public static class DbSeeder
{
    /// <summary>Temel veride oluşturulan ilk sınıfın adı (demo verisi de bunu kullanır).</summary>
    public const string VarsayilanSinif = "Bilgisayar Müh. 2-A";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        await db.Database.MigrateAsync();

        if (!await db.Users.AnyAsync())
            await TemelVeriAsync(db, config, userManager);

        // Tanıtım için zengin örnek veri (yalnızca bir kez eklenir)
        var dosya = scope.ServiceProvider.GetRequiredService<IDosyaService>();
        await DemoVeriSeeder.SeedAsync(db, config, userManager, dosya);
    }

    /// <summary>
    /// Kullanıcıyı Identity ile oluşturur (şifre hash'lenir, e-posta normalize edilir) ve rolüne ekler.
    /// Roller (Admin, Teacher, Student) migration'da HasData ile eklenmiştir.
    /// </summary>
    public static async Task<AppUser> KullaniciOlusturAsync(UserManager<AppUser> userManager,
        string ad, string email, Role rol, string sifre, string? ogrenciNo = null, int? sinifId = null)
    {
        var k = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = ad,
            StudentNumber = ogrenciNo,
            ClassroomId = sinifId
        };
        var sonuc = await userManager.CreateAsync(k, sifre);
        if (sonuc.Succeeded)
            sonuc = await userManager.AddToRoleAsync(k, rol.ToString());
        if (!sonuc.Succeeded)
            throw new InvalidOperationException(
                $"Başlangıç kullanıcısı oluşturulamadı ({email}): " + string.Join(" ", sonuc.Errors.Select(e => e.Description)));
        return k;
    }

    private static async Task TemelVeriAsync(AppDbContext db, IConfiguration config, UserManager<AppUser> userManager)
    {
        var seed = config.GetSection("Seed");
        var sifre = seed["DemoSifre"] ?? "Demo123!";

        var admin = await KullaniciOlusturAsync(userManager, "Sistem Yöneticisi",
            seed["AdminEmail"] ?? "admin@odevportali.test", Role.Admin, sifre);
        var ogretmen = await KullaniciOlusturAsync(userManager, "Demo Öğretmen",
            seed["OgretmenEmail"] ?? "ogretmen@odevportali.test", Role.Teacher, sifre);
        // Demo öğrencinin sınıfı; ders bu sınıfa açılır, öğrenci derse kendiliğinden kayıtlı olur
        var sinif = new Classroom { Name = VarsayilanSinif, Description = "2. sınıf, A şubesi" };
        db.Classrooms.Add(sinif);
        await db.SaveChangesAsync();

        await KullaniciOlusturAsync(userManager, "Demo Öğrenci",
            seed["OgrenciEmail"] ?? "ogrenci@odevportali.test", Role.Student, sifre, "B000000000", sinif.Id);

        var ders = new Course
        {
            Code = "BSM301",
            Name = "İnternet Programcılığı",
            Description = "ASP.NET Core MVC ile web uygulama geliştirme.",
            TeacherId = ogretmen.Id
        };
        ders.Classrooms.Add(new CourseClassroom { ClassroomId = sinif.Id });
        db.Courses.Add(ders);
        await db.SaveChangesAsync();

        var odev = new Assignment
        {
            CourseId = ders.Id,
            Title = "MVC Giriş Ödevi",
            Description = "Basit bir ASP.NET Core MVC projesi oluşturup zip olarak yükleyiniz.",
            DueDate = DateTime.Today.AddDays(7).AddHours(23).AddMinutes(59)
        };
        odev.Classrooms.Add(new AssignmentClassroom { ClassroomId = sinif.Id });
        db.Assignments.Add(odev);
        db.Announcements.Add(new Announcement
        {
            Title = "Ödev Dağıtım Portalına Hoş Geldiniz",
            Content = "Ödevlerinizi bu portal üzerinden takip edip teslim edebilirsiniz.",
            AuthorId = admin.Id
        });
        await db.SaveChangesAsync();
    }
}
