using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

public class Duyuru : BaseEntity
{
    [Required, StringLength(200)]
    public string Baslik { get; set; } = null!;

    [Required]
    public string Icerik { get; set; } = null!;

    /// <summary>Null ise genel (tüm site) duyurusudur.</summary>
    public int? DersId { get; set; }
    public Ders? Ders { get; set; }

    public int YazarId { get; set; }
    public Kullanici Yazar { get; set; } = null!;
}
