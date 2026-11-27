using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace OdevPortali.Models.ViewModels;

public class DuyuruFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Başlık")]
    public string Baslik { get; set; } = null!;

    [Required(ErrorMessage = "İçerik zorunludur.")]
    [Display(Name = "İçerik")]
    public string Icerik { get; set; } = null!;

    [Display(Name = "Ders")]
    public int? DersId { get; set; }

    public IEnumerable<SelectListItem> Dersler { get; set; } = Enumerable.Empty<SelectListItem>();
}
