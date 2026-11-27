using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

public class Ders : BaseEntity
{
    [Required, StringLength(20)]
    public string Kod { get; set; } = null!;

    [Required, StringLength(150)]
    public string Ad { get; set; } = null!;

    [StringLength(1000)]
    public string? Aciklama { get; set; }

    public bool AktifMi { get; set; } = true;

    public int OgretmenId { get; set; }
    public Kullanici Ogretmen { get; set; } = null!;

    public ICollection<DersKayit> Kayitlar { get; set; } = new List<DersKayit>();
    public ICollection<Odev> Odevler { get; set; } = new List<Odev>();
    public ICollection<Duyuru> Duyurular { get; set; } = new List<Duyuru>();
}
