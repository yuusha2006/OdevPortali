using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

/// <summary>
/// Sistemdeki kullanıcı (Admin, Öğretmen veya Öğrenci). Veritabanında "Kullanicilar" tablosu.
/// Controller'ların "User" (ClaimsPrincipal) özelliğiyle karışmasın diye adı AppUser.
/// </summary>
public class AppUser : BaseEntity
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = null!;

    [Required, StringLength(150), EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    public string PasswordHash { get; set; } = null!;

    public Role Role { get; set; } = Role.Student;

    [StringLength(20)]
    public string? StudentNumber { get; set; }

    public bool IsActive { get; set; } = true;

    // Navigation
    public ICollection<Course> TaughtCourses { get; set; } = new List<Course>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    public ICollection<Announcement> Announcements { get; set; } = new List<Announcement>();
}
