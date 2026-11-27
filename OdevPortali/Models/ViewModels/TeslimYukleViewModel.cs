using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.ViewModels;

public class TeslimYukleViewModel
{
    public int OdevId { get; set; }

    [Required(ErrorMessage = "Dosya seçiniz.")]
    [Display(Name = "Dosya")]
    public IFormFile Dosya { get; set; } = null!;

    [StringLength(1000)]
    [Display(Name = "Not (isteğe bağlı)")]
    public string? OgrenciNotu { get; set; }
}
