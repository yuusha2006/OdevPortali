using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.ViewModels;

/// <summary>Roller sayfasındaki bir satır.</summary>
public class RolListeItem
{
    public int Id { get; set; }
    public string Ad { get; set; } = null!;
    public string? Aciklama { get; set; }
    public int KullaniciSayisi { get; set; }
    public List<string> Yetkiler { get; set; } = new();

    /// <summary>Admin, Teacher, Student: adı değiştirilemez, silinemez.</summary>
    public bool SistemRolu { get; set; }

    /// <summary>Admin bütün yetkilere sahiptir; yetkileri düzenlenemez.</summary>
    public bool TumYetkiler { get; set; }
}

/// <summary>Rol ekleme/düzenleme formu: ad, açıklama ve yetki kutucukları.</summary>
public class RolFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Rol adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Rol adı en fazla 50 karakter olabilir.")]
    [RegularExpression(@"^[\p{L}0-9 _-]+$", ErrorMessage = "Rol adında yalnızca harf, rakam, boşluk, - ve _ kullanılabilir.")]
    [Display(Name = "Rol adı")]
    public string Ad { get; set; } = "";

    [StringLength(200)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    /// <summary>İşaretlenen yetki kodları (ör. "Ders.Yonet").</summary>
    public List<string> SeciliYetkiler { get; set; } = new();

    public bool SistemRolu { get; set; }
    public bool TumYetkiler { get; set; }
}
