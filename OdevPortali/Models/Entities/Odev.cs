using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

public class Odev : BaseEntity
{
    [Required, StringLength(200)]
    public string Baslik { get; set; } = null!;

    [Required]
    public string Aciklama { get; set; } = null!;

    [StringLength(300)]
    public string? EkDosyaYolu { get; set; }

    public DateTime YayinTarihi { get; set; } = DateTime.Now;
    public DateTime TeslimTarihi { get; set; }

    public int MaksPuan { get; set; } = 100;

    public bool GecTeslimeIzin { get; set; }

    /// <summary>Virgülle ayrılmış uzantılar, ör: ".pdf,.zip,.docx"</summary>
    [StringLength(200)]
    public string IzinliUzantilar { get; set; } = ".pdf,.zip,.rar,.docx";

    public int MaksDosyaBoyutuMB { get; set; } = 10;

    public int DersId { get; set; }
    public Ders Ders { get; set; } = null!;

    public ICollection<Teslim> Teslimler { get; set; } = new List<Teslim>();

    public bool SuresiDolduMu => DateTime.Now > TeslimTarihi;
}
