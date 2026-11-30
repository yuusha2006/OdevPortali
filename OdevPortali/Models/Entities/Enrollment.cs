namespace OdevPortali.Models.Entities;

/// <summary>Öğrenci - Ders çoka-çok ilişki tablosu (ders kaydı). Veritabanında "DersKayitlari" tablosu.</summary>
public class Enrollment : BaseEntity
{
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int StudentId { get; set; }
    public AppUser Student { get; set; } = null!;
}
