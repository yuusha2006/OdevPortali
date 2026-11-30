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
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();

        await db.Database.MigrateAsync();

        if (!await db.Users.AnyAsync())
            await TemelVeriAsync(db, config, hasher);

        // Tanıtım için zengin örnek veri (yalnızca bir kez eklenir)
        var dosya = scope.ServiceProvider.GetRequiredService<IDosyaService>();
        await DemoVeriSeeder.SeedAsync(db, config, hasher, dosya);
    }

    private static async Task TemelVeriAsync(AppDbContext db, IConfiguration config, IPasswordHasher<AppUser> hasher)
    {
        var seed = config.GetSection("Seed");
        var sifre = seed["DemoSifre"] ?? "Demo123!";

        AppUser Olustur(string ad, string email, Role rol, string? no = null)
        {
            var k = new AppUser { FullName = ad, Email = email, Role = rol, StudentNumber = no };
            k.PasswordHash = hasher.HashPassword(k, sifre);
            return k;
        }

        var admin = Olustur("Sistem Yöneticisi", seed["AdminEmail"] ?? "admin@odevportali.test", Role.Admin);
        var ogretmen = Olustur("Demo Öğretmen", seed["OgretmenEmail"] ?? "ogretmen@odevportali.test", Role.Teacher);
        var ogrenci = Olustur("Demo Öğrenci", seed["OgrenciEmail"] ?? "ogrenci@odevportali.test", Role.Student, "B000000000");
        db.Users.AddRange(admin, ogretmen, ogrenci);
        await db.SaveChangesAsync();

        var ders = new Course
        {
            Code = "BSM301",
            Name = "İnternet Programcılığı",
            Description = "ASP.NET Core MVC ile web uygulama geliştirme.",
            TeacherId = ogretmen.Id
        };
        db.Courses.Add(ders);
        await db.SaveChangesAsync();

        db.Enrollments.Add(new Enrollment { CourseId = ders.Id, StudentId = ogrenci.Id });
        db.Assignments.Add(new Assignment
        {
            CourseId = ders.Id,
            Title = "MVC Giriş Ödevi",
            Description = "Basit bir ASP.NET Core MVC projesi oluşturup zip olarak yükleyiniz.",
            DueDate = DateTime.Today.AddDays(7).AddHours(23).AddMinutes(59)
        });
        db.Announcements.Add(new Announcement
        {
            Title = "Ödev Dağıtım Portalına Hoş Geldiniz",
            Content = "Ödevlerinizi bu portal üzerinden takip edip teslim edebilirsiniz.",
            AuthorId = admin.Id
        });
        await db.SaveChangesAsync();
    }
}
