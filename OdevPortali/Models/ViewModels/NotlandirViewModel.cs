using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.ViewModels;

/// <summary>AJAX ile notlandırma için kullanılır.</summary>
public class NotlandirViewModel
{
    public int TeslimId { get; set; }

    [Required(ErrorMessage = "Puan zorunludur.")]
    [Range(0, 1000, ErrorMessage = "Geçersiz puan.")]
    public int Puan { get; set; }

    [StringLength(2000)]
    public string? GeriBildirim { get; set; }
}
