using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.ViewModels;

/// <summary>
/// AJAX ile notlandırma veya iade için kullanılır.
/// IadeEt = true ise puan verilmez; öğrenci geri bildirime göre dosyasını yeniden yükler.
/// </summary>
public class NotlandirViewModel
{
    public int TeslimId { get; set; }

    public bool IadeEt { get; set; }

    [Range(0, 1000, ErrorMessage = "Geçersiz puan.")]
    public int? Puan { get; set; }

    [StringLength(2000)]
    public string? GeriBildirim { get; set; }
}
