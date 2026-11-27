namespace OdevPortali.Models.Entities;

/// <summary>Öğrenci - Ders çoka-çok ilişki tablosu.</summary>
public class DersKayit : BaseEntity
{
    public int DersId { get; set; }
    public Ders Ders { get; set; } = null!;

    public int OgrenciId { get; set; }
    public Kullanici Ogrenci { get; set; } = null!;
}
