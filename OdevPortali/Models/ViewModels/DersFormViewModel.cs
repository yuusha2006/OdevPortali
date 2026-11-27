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
}

public class DersOgrencileriViewModel
{
    public int DersId { get; set; }
    public string DersAdi { get; set; } = null!;
    public string DersKodu { get; set; } = null!;
    public List<(int KayitId, int OgrenciId, string AdSoyad, string? OgrenciNo, string Email, DateTime Tarih)> Kayitlilar { get; set; } = new();
    public IEnumerable<SelectListItem> EklenebilirOgrenciler { get; set; } = Enumerable.Empty<SelectListItem>();
}
