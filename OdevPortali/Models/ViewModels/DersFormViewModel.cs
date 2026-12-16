using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace OdevPortali.Models.ViewModels;

public class DersFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ders kodu zorunludur.")]
    [StringLength(20)]
    [Display(Name = "Ders Kodu")]
    public string Kod { get; set; } = null!;

    [Required(ErrorMessage = "Ders adı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Ders Adı")]
    public string Ad { get; set; } = null!;

    [StringLength(1000)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Display(Name = "Aktif")]
    public bool AktifMi { get; set; } = true;

    [Display(Name = "Öğretmen")]
    public int OgretmenId { get; set; }

    public IEnumerable<SelectListItem> Ogretmenler { get; set; } = Enumerable.Empty<SelectListItem>();

    /// <summary>Dersin açılacağı sınıflar. Bu sınıflardaki öğrenciler derse kendiliğinden kayıtlı olur.</summary>
    [Display(Name = "Açık olduğu sınıflar")]
    public List<int> SinifIdleri { get; set; } = new();

    public List<SelectListItem> Siniflar { get; set; } = new();
}

/// <summary>Bir dersin öğrencileri, sınıf sınıf. Öğretmen bir sınıf seçer, yalnızca o sınıfın öğrencilerini görür.</summary>
public class DersOgrencileriViewModel
{
    public int DersId { get; set; }
    public string DersAdi { get; set; } = null!;
    public string DersKodu { get; set; } = null!;
    public List<(int Id, string Ad, int OgrenciSayisi)> Siniflar { get; set; } = new();
    public int? SeciliSinifId { get; set; }
    public List<(string AdSoyad, string? OgrenciNo, string Email, int TeslimSayisi)> Ogrenciler { get; set; } = new();
    public int OdevSayisi { get; set; }
}
