using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

/// <summary>Duyuru. Veritabanında "Duyurular" tablosu.</summary>
public class Announcement : BaseEntity
{
    [Required, StringLength(200)]
    public string Title { get; set; } = null!;

    [Required]
    public string Content { get; set; } = null!;

    /// <summary>Null ise genel (tüm site) duyurusudur.</summary>
    public int? CourseId { get; set; }
    public Course? Course { get; set; }

    public int AuthorId { get; set; }
    public AppUser Author { get; set; } = null!;
}
