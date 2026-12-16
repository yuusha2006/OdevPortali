using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace OdevPortali.Models.Entities;

/// <summary>
/// Sistemdeki kullanıcı (Admin, Öğretmen veya Öğrenci). ASP.NET Core Identity'nin
/// IdentityUser&lt;int&gt; sınıfından türer; veritabanında "AspNetUsers" tablosu.
/// Email, UserName, PasswordHash, SecurityStamp, kilitlenme (lockout) gibi alanlar Identity'den gelir;
/// burada yalnızca projeye özel alanlar tanımlanır. Rol bilgisi AspNetUserRoles tablosundadır.
/// </summary>
public class AppUser : IdentityUser<int>, IEntity
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = null!;

    [StringLength(20)]
    public string? StudentNumber { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Öğrencinin sınıfı (öğretmen ve yöneticide boş).</summary>
    public int? ClassroomId { get; set; }
    public Classroom? Classroom { get; set; }

    // Navigation
    public ICollection<AppUserRole> UserRoles { get; set; } = new List<AppUserRole>();
    public ICollection<Course> TaughtCourses { get; set; } = new List<Course>();
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    public ICollection<Announcement> Announcements { get; set; } = new List<Announcement>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    /// <summary>Listelerde gösterilecek rol adı (UserRoles + Role yüklenmişse). Tabloya yazılmaz.</summary>
    [NotMapped]
    public string? RoleName => UserRoles.OrderBy(r => r.RoleId).Select(r => r.Role?.Name).FirstOrDefault();
}
