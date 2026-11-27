using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

public class Kullanici : BaseEntity
{
    [Required, StringLength(100)]
    public string AdSoyad { get; set; } = null!;

    [Required, StringLength(150), EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    public string SifreHash { get; set; } = null!;

    public Rol Rol { get; set; } = Rol.Ogrenci;

    [StringLength(20)]
    public string? OgrenciNo { get; set; }

    public bool AktifMi { get; set; } = true;

    // Navigation
    public ICollection<Ders> VerdigiDersler { get; set; } = new List<Ders>();
    public ICollection<DersKayit> DersKayitlari { get; set; } = new List<DersKayit>();
    public ICollection<Teslim> Teslimler { get; set; } = new List<Teslim>();
    public ICollection<Duyuru> Duyurular { get; set; } = new List<Duyuru>();
}
