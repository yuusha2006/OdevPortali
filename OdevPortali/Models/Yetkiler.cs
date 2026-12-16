namespace OdevPortali.Models;

/// <summary>
/// Yönetim panelindeki yetkiler (izinler). Bir role verilen yetkiler AspNetRoleClaims tablosunda
/// ClaimType = "Yetki", ClaimValue = yetki kodu olarak tutulur. Kullanıcı giriş yapınca rolünün
/// yetkileri cookie'ye claim olarak yazılır; her yetki için aynı adda bir politika (policy) vardır.
/// Admin rolü bütün yetkilere sahip sayılır (tabloda kaydı olmasa da).
/// </summary>
public static class Yetkiler
{
    public const string ClaimTuru = "Yetki";

    public const string PanelGiris = "Panel.Giris";
    public const string TumDersler = "Ders.Tumu";
    public const string DersYonet = "Ders.Yonet";
    public const string OdevYonet = "Odev.Yonet";
    public const string TeslimNotlandir = "Teslim.Notlandir";
    public const string DuyuruYonet = "Duyuru.Yonet";
    public const string KullaniciYonet = "Kullanici.Yonet";
    public const string RolYonet = "Rol.Yonet";
    public const string SinifYonet = "Sinif.Yonet";

    public record Tanim(string Kod, string Ad, string Aciklama);

    /// <summary>Rol formunda kutucuk olarak gösterilen bütün yetkiler.</summary>
    public static readonly IReadOnlyList<Tanim> Tumu = new[]
    {
        new Tanim(PanelGiris, "Yönetim paneline giriş", "Panele girip genel bakışı görür. Diğer panel yetkileri için gereklidir."),
        new Tanim(DersYonet, "Ders yönetimi", "Ders ekler, düzenler, siler; derse öğrenci kaydeder."),
        new Tanim(OdevYonet, "Ödev yönetimi", "Ödev yayınlar, düzenler, siler."),
        new Tanim(TeslimNotlandir, "Teslim değerlendirme", "Teslimleri indirir, not verir, iade eder."),
        new Tanim(DuyuruYonet, "Duyuru yönetimi", "Ders duyurusu yayınlar, düzenler, siler."),
        new Tanim(TumDersler, "Tüm derslere erişim", "Yalnızca kendi dersleri değil, sistemdeki bütün dersler üzerinde işlem yapar; genel duyuru yayınlar."),
        new Tanim(KullaniciYonet, "Kullanıcı yönetimi", "Kullanıcı ekler, düzenler, rolünü ve sınıfını değiştirir, pasif yapar."),
        new Tanim(SinifYonet, "Sınıf yönetimi", "Sınıf (öğrenci grubu) ekler, düzenler, siler; sınıfların öğrencilerini ve derslerini görür."),
        new Tanim(RolYonet, "Rol ve yetki yönetimi", "Rol ekler, siler ve rollerin yetkilerini değiştirir.")
    };
}
