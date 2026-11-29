using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.ViewModels;

/// <summary>Profil sayfası: hesap bilgileri ve şifre değiştirme formlarını birlikte taşır.</summary>
public class ProfilSayfaViewModel
{
    public ProfilBilgiViewModel Bilgi { get; set; } = new();
    public SifreDegistirViewModel Sifre { get; set; } = new();

    // Yalnızca gösterim
    public string Email { get; set; } = null!;
    public string RolAdi { get; set; } = null!;
    public string? OgrenciNo { get; set; }
    public DateTime KayitTarihi { get; set; }
}

public class ProfilBilgiViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = null!;
}

public class SifreDegistirViewModel
{
    [Required(ErrorMessage = "Mevcut şifrenizi girin.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mevcut şifre")]
    public string MevcutSifre { get; set; } = null!;

    [Required(ErrorMessage = "Yeni şifreyi girin.")]
    [StringLength(50, MinimumLength = 6, ErrorMessage = "Yeni şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre")]
    public string YeniSifre { get; set; } = null!;

    [Required(ErrorMessage = "Yeni şifreyi tekrar girin.")]
    [Compare(nameof(YeniSifre), ErrorMessage = "Yeni şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre (tekrar)")]
    public string YeniSifreTekrar { get; set; } = null!;
}
