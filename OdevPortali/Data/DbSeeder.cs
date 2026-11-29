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
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Kullanici>>();

        await db.Database.MigrateAsync();

        if (!await db.Kullanicilar.AnyAsync())
            await TemelVeriAsync(db, config, hasher);

        // Tanıtım için zengin örnek veri (yalnızca bir kez eklenir)
        var dosya = scope.ServiceProvider.GetRequiredService<IDosyaService>();
        await DemoVeriSeeder.SeedAsync(db, config, hasher, dosya);
    }

    private static async Task TemelVeriAsync(AppDbContext db, IConfiguration config, IPasswordHasher<Kullanici> hasher)
    {
        var seed = config.GetSection("Seed");
        var sifre = seed["DemoSifre"] ?? "Demo123!";

        Kullanici Olustur(string ad, string email, Rol rol, string? no = null)
        {
            var k = new Kullanici { AdSoyad = ad, Email = email, Rol = rol, OgrenciNo = no };
            k.SifreHash = hasher.HashPassword(k, sifre);
            return k;
        }

        var admin = Olustur("Sistem Yöneticisi", seed["AdminEmail"] ?? "admin@odevportali.test", Rol.Admin);
        var ogretmen = Olustur("Demo Öğretmen", seed["OgretmenEmail"] ?? "ogretmen@odevportali.test", Rol.Ogretmen);
        var ogrenci = Olustur("Demo Öğrenci", seed["OgrenciEmail"] ?? "ogrenci@odevportali.test", Rol.Ogrenci, "B000000000");
        db.Kullanicilar.AddRange(admin, ogretmen, ogrenci);
        await db.SaveChangesAsync();

        var ders = new Ders
        {
            Kod = "BSM301",
            Ad = "İnternet Programcılığı",
            Aciklama = "ASP.NET Core MVC ile web uygulama geliştirme.",
            OgretmenId = ogretmen.Id
        };
        db.Dersler.Add(ders);
        await db.SaveChangesAsync();

        db.DersKayitlari.Add(new DersKayit { DersId = ders.Id, OgrenciId = ogrenci.Id });
        db.Odevler.Add(new Odev
        {
            DersId = ders.Id,
            Baslik = "MVC Giriş Ödevi",
            Aciklama = "Basit bir ASP.NET Core MVC projesi oluşturup zip olarak yükleyiniz.",
            TeslimTarihi = DateTime.Today.AddDays(7).AddHours(23).AddMinutes(59)
        });
        db.Duyurular.Add(new Duyuru
        {
            Baslik = "Ödev Dağıtım Portalına Hoş Geldiniz",
            Icerik = "Ödevlerinizi bu portal üzerinden takip edip teslim edebilirsiniz.",
            YazarId = admin.Id
        });
        await db.SaveChangesAsync();
    }
}
