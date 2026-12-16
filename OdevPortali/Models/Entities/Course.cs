using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

/// <summary>Ders. Veritabanında "Dersler" tablosu.</summary>
public class Course : BaseEntity
{
    [Required, StringLength(20)]
    public string Code { get; set; } = null!;

    [Required, StringLength(150)]
    public string Name { get; set; } = null!;

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public int TeacherId { get; set; }
    public AppUser Teacher { get; set; } = null!;

    /// <summary>Dersin açık olduğu sınıflar. Bu sınıflardaki öğrenciler derse kayıtlı sayılır.</summary>
    public ICollection<CourseClassroom> Classrooms { get; set; } = new List<CourseClassroom>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    public ICollection<Announcement> Announcements { get; set; } = new List<Announcement>();
}
