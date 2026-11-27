using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

public class Teslim : BaseEntity
{
    public int OdevId { get; set; }
    public Odev Odev { get; set; } = null!;

    public int OgrenciId { get; set; }
    public Kullanici Ogrenci { get; set; } = null!;

    [Required, StringLength(300)]
    public string DosyaYolu { get; set; } = null!;

    [StringLength(260)]
    public string OrijinalDosyaAdi { get; set; } = null!;

    [StringLength(1000)]
    public string? OgrenciNotu { get; set; }

    public DateTime TeslimTarihi { get; set; } = DateTime.Now;

    public bool GecTeslimMi { get; set; }

    public int? Puan { get; set; }

    [StringLength(2000)]
    public string? GeriBildirim { get; set; }

    public DateTime? NotlandirmaTarihi { get; set; }

    public TeslimDurumu Durum { get; set; } = TeslimDurumu.Bekliyor;
}
