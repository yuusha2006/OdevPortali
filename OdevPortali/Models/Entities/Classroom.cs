using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

/// <summary>
/// Sınıf (öğrenci grubu), ör. "Bilgisayar Müh. 2-A". Veritabanında "Siniflar" tablosu.
/// Her öğrenci bir sınıfa aittir. Bir ders bir veya birden fazla sınıfa açılır (DersSiniflari);
/// öğrenci, sınıfına açılan derslere kendiliğinden kayıtlı sayılır. Ödevler de sınıf seçilerek verilir (OdevSiniflari).
/// </summary>
public class Classroom : BaseEntity
{
    [Required, StringLength(60)]
    public string Name { get; set; } = null!;

    [StringLength(200)]
    public string? Description { get; set; }

    public ICollection<AppUser> Students { get; set; } = new List<AppUser>();
    public ICollection<CourseClassroom> Courses { get; set; } = new List<CourseClassroom>();
    public ICollection<AssignmentClassroom> Assignments { get; set; } = new List<AssignmentClassroom>();
}

/// <summary>Ders hangi sınıflara açık? (çoka-çok, "DersSiniflari" tablosu)</summary>
public class CourseClassroom
{
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int ClassroomId { get; set; }
    public Classroom Classroom { get; set; } = null!;
}

/// <summary>Ödev hangi sınıflara verildi? (çoka-çok, "OdevSiniflari" tablosu)</summary>
public class AssignmentClassroom
{
    public int AssignmentId { get; set; }
    public Assignment Assignment { get; set; } = null!;

    public int ClassroomId { get; set; }
    public Classroom Classroom { get; set; } = null!;
}
