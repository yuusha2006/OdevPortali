using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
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

    /// <summary>AspNetRoles tablosundaki rol adı (Admin, Teacher, Student veya özel bir rol).</summary>
    [Required(ErrorMessage = "Rol seçiniz.")]
    [Display(Name = "Rol")]
    public string Rol { get; set; } = nameof(Role.Student);

    /// <summary>Rol seçim kutusunun seçenekleri (formdan gelmez, controller doldurur).</summary>
    [ValidateNever]
    public List<SelectListItem> Roller { get; set; } = new();

    /// <summary>Öğrencinin sınıfı; öğrenci, sınıfına açılan derslere kendiliğinden kayıtlı olur.</summary>
    [Display(Name = "Sınıf")]
    public int? SinifId { get; set; }

    [ValidateNever]
    public List<SelectListItem> Siniflar { get; set; } = new();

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
