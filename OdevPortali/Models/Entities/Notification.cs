using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

/// <summary>
/// Kullanıcıya gönderilen bildirim ("Bildirimler" tablosu). SignalR bildirimi anlık gösterir;
/// burada saklanan kayıt sayesinde kullanıcı çevrimdışıyken kaçırdıklarını Bildirimlerim sayfasında görür.
/// </summary>
public class Notification : BaseEntity
{
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;

    /// <summary>Simge ve renk için: "teslim", "not", "iade", "duyuru".</summary>
    [Required, StringLength(20)]
    public string Type { get; set; } = null!;

    [Required, StringLength(300)]
    public string Message { get; set; } = null!;

    /// <summary>Bildirime tıklanınca gidilecek site içi adres.</summary>
    [StringLength(200)]
    public string? Url { get; set; }

    public bool IsRead { get; set; }
}
