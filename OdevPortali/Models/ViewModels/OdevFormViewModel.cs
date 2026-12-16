using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace OdevPortali.Models.ViewModels;

public class OdevFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Başlık")]
    public string Baslik { get; set; } = null!;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [Display(Name = "Açıklama")]
    public string Aciklama { get; set; } = null!;

    [Required(ErrorMessage = "Ders seçiniz.")]
    [Display(Name = "Ders")]
    public int DersId { get; set; }

    [Required(ErrorMessage = "Teslim tarihi zorunludur.")]
    [Display(Name = "Teslim Tarihi")]
    public DateTime TeslimTarihi { get; set; } = DateTime.Today.AddDays(7).AddHours(23).AddMinutes(59);

    [Range(1, 1000)]
    [Display(Name = "Maks. Puan")]
    public int MaksPuan { get; set; } = 100;

    [Display(Name = "Geç teslime izin ver")]
    public bool GecTeslimeIzin { get; set; }

    [Display(Name = "İzinli Uzantılar")]
    public string IzinliUzantilar { get; set; } = ".pdf,.zip,.rar,.docx";

    [Range(1, 100)]
    [Display(Name = "Maks. Dosya Boyutu (MB)")]
    public int MaksDosyaBoyutuMB { get; set; } = 10;

    [Display(Name = "Ek Dosya")]
    public IFormFile? EkDosya { get; set; }

    public string? MevcutEkDosyaYolu { get; set; }

    public IEnumerable<SelectListItem> Dersler { get; set; } = Enumerable.Empty<SelectListItem>();

    /// <summary>Ödevin verileceği sınıflar (seçilen dersin açık olduğu sınıflardan). Yalnızca bu sınıflar ödevi görür.</summary>
    [Display(Name = "Hangi sınıflara")]
    public List<int> SinifIdleri { get; set; } = new();

    /// <summary>Her dersin sınıfları; form ders değişince sınıf kutucuklarını buna göre gösterir.</summary>
    public List<DersSinifSecenegi> DersSiniflari { get; set; } = new();
}

public record DersSinifSecenegi(int DersId, int SinifId, string SinifAdi);
