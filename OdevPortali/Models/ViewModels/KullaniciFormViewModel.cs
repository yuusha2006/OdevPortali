using System.ComponentModel.DataAnnotations;
using OdevPortali.Models.Entities;

namespace OdevPortali.Models.ViewModels;

public class KullaniciFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = null!;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = null!;

    [Display(Name = "Rol")]
    public Role Rol { get; set; } = Role.Student;

    [StringLength(20)]
    [Display(Name = "Öğrenci No")]
    public string? OgrenciNo { get; set; }

    /// <summary>Yeni kullanıcıda zorunlu, düzenlemede boş bırakılırsa değişmez.</summary>
    [StringLength(50, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    [Display(Name = "Aktif")]
    public bool AktifMi { get; set; } = true;
}

public class AktiflikViewModel
{
    public int Id { get; set; }
}
