using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;
using OdevPortali.Models.Entities;

namespace OdevPortali.Data;

/// <summary>
/// Sınıf ve özellik adları İngilizcedir; veritabanındaki tablo ve sütunlar ise Türkçe adlarıyla kalır.
/// Eşleme aşağıda Fluent API ile yapılır (ToTable / HasColumnName). Böylece ad değişikliği için
/// migration gerekmez ve mevcut veri korunur.
/// Kullanıcı ve rol tabloları ASP.NET Core Identity'den gelir (AspNetUsers, AspNetRoles, AspNetUserRoles ...);
/// bu yüzden bağlam IdentityDbContext'ten türer.
/// </summary>
public class AppDbContext : IdentityDbContext<AppUser, AppRole, int,
    IdentityUserClaim<int>, AppUserRole, IdentityUserLogin<int>, IdentityRoleClaim<int>, IdentityUserToken<int>>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // Users ve Roles DbSet'leri IdentityDbContext'ten gelir
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---------- AppUser (AspNetUsers) ----------
        // Identity'nin kendi sütunları (Email, PasswordHash ...) İngilizce kalır; projeye özel sütunlar Türkçe.
        modelBuilder.Entity<AppUser>(e =>
        {
            e.Property(x => x.FullName).HasColumnName("AdSoyad");
            e.Property(x => x.StudentNumber).HasColumnName("OgrenciNo");
            e.Property(x => x.IsActive).HasColumnName("AktifMi");
            e.Property(x => x.CreatedAt).HasColumnName("OlusturmaTarihi");
            e.HasIndex(x => x.StudentNumber).IsUnique().HasFilter("[OgrenciNo] IS NOT NULL");
        });

        // ---------- AppRole (AspNetRoles) ----------
        modelBuilder.Entity<AppRole>(e =>
        {
            e.Property(x => x.Description).HasColumnName("Aciklama");
            // Sistem rolleri migration ile eklenir; Id'ler eski "Rol" sütunundaki sayılarla aynıdır
            e.HasData(
                new AppRole { Id = (int)Role.Admin, Name = nameof(Role.Admin), NormalizedName = "ADMIN", ConcurrencyStamp = "rol-admin", Description = "Yönetici: tüm dersler, kullanıcılar ve roller" },
                new AppRole { Id = (int)Role.Teacher, Name = nameof(Role.Teacher), NormalizedName = "TEACHER", ConcurrencyStamp = "rol-teacher", Description = "Öğretmen: kendi dersleri, ödevleri ve teslimleri" },
                new AppRole { Id = (int)Role.Student, Name = nameof(Role.Student), NormalizedName = "STUDENT", ConcurrencyStamp = "rol-student", Description = "Öğrenci: kayıtlı olduğu derslerin ödevleri" });
        });

        // ---------- AppUserRole (AspNetUserRoles) ----------
        modelBuilder.Entity<AppUserRole>(e =>
        {
            e.HasOne(x => x.User).WithMany(u => u.UserRoles).HasForeignKey(x => x.UserId).IsRequired();
            e.HasOne(x => x.Role).WithMany(r => r.UserRoles).HasForeignKey(x => x.RoleId).IsRequired();
        });

        // ---------- Rol yetkileri (AspNetRoleClaims) ----------
        // Öğretmenin varsayılan yetkileri. Admin bütün yetkilere sahip sayıldığı için kaydı yoktur;
        // öğrenci paneli kullanmaz. Rol yönetimi sayfasından değiştirilebilir.
        string[] ogretmenYetkileri =
            { Yetkiler.PanelGiris, Yetkiler.DersYonet, Yetkiler.OdevYonet, Yetkiler.TeslimNotlandir, Yetkiler.DuyuruYonet };
        modelBuilder.Entity<IdentityRoleClaim<int>>().HasData(ogretmenYetkileri.Select((y, i) => new IdentityRoleClaim<int>
        {
            Id = i + 1,
            RoleId = (int)Role.Teacher,
            ClaimType = Yetkiler.ClaimTuru,
            ClaimValue = y
        }));

        // ---------- Course (Dersler) ----------
        modelBuilder.Entity<Course>(e =>
        {
            e.ToTable("Dersler");
            e.Property(x => x.Code).HasColumnName("Kod");
            e.Property(x => x.Name).HasColumnName("Ad");
            e.Property(x => x.Description).HasColumnName("Aciklama");
            e.Property(x => x.IsActive).HasColumnName("AktifMi");
            e.Property(x => x.TeacherId).HasColumnName("OgretmenId");
            e.HasIndex(x => x.Code).IsUnique();
            e.HasOne(x => x.Teacher)
             .WithMany(u => u.TaughtCourses)
             .HasForeignKey(x => x.TeacherId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Classroom (Siniflar) ----------
        modelBuilder.Entity<Classroom>(e =>
        {
            e.ToTable("Siniflar");
            e.Property(x => x.Name).HasColumnName("Ad");
            e.Property(x => x.Description).HasColumnName("Aciklama");
            e.HasIndex(x => x.Name).IsUnique();
            // Öğrencinin sınıfı; içinde öğrenci olan sınıf silinemez
            e.HasMany(x => x.Students)
             .WithOne(u => u.Classroom)
             .HasForeignKey(u => u.ClassroomId)
             .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AppUser>().Property(x => x.ClassroomId).HasColumnName("SinifId");

        // ---------- CourseClassroom (DersSiniflari, çoka-çok) ----------
        modelBuilder.Entity<CourseClassroom>(e =>
        {
            e.ToTable("DersSiniflari");
            e.HasKey(x => new { x.CourseId, x.ClassroomId });
            e.Property(x => x.CourseId).HasColumnName("DersId");
            e.Property(x => x.ClassroomId).HasColumnName("SinifId");
            e.HasOne(x => x.Course).WithMany(c => c.Classrooms).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Classroom).WithMany(s => s.Courses).HasForeignKey(x => x.ClassroomId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- AssignmentClassroom (OdevSiniflari, çoka-çok) ----------
        modelBuilder.Entity<AssignmentClassroom>(e =>
        {
            e.ToTable("OdevSiniflari");
            e.HasKey(x => new { x.AssignmentId, x.ClassroomId });
            e.Property(x => x.AssignmentId).HasColumnName("OdevId");
            e.Property(x => x.ClassroomId).HasColumnName("SinifId");
            e.HasOne(x => x.Assignment).WithMany(a => a.Classrooms).HasForeignKey(x => x.AssignmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Classroom).WithMany(s => s.Assignments).HasForeignKey(x => x.ClassroomId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- Assignment (Odevler) ----------
        modelBuilder.Entity<Assignment>(e =>
        {
            e.ToTable("Odevler");
            e.Property(x => x.Title).HasColumnName("Baslik");
            e.Property(x => x.Description).HasColumnName("Aciklama");
            e.Property(x => x.AttachmentPath).HasColumnName("EkDosyaYolu");
            e.Property(x => x.PublishedAt).HasColumnName("YayinTarihi");
            e.Property(x => x.DueDate).HasColumnName("TeslimTarihi");
            e.Property(x => x.MaxScore).HasColumnName("MaksPuan");
            e.Property(x => x.AllowLateSubmission).HasColumnName("GecTeslimeIzin");
            e.Property(x => x.AllowedExtensions).HasColumnName("IzinliUzantilar");
            e.Property(x => x.MaxFileSizeMB).HasColumnName("MaksDosyaBoyutuMB");
            e.Property(x => x.CourseId).HasColumnName("DersId");
            e.Ignore(x => x.IsOverdue);
            e.HasOne(x => x.Course)
             .WithMany(c => c.Assignments)
             .HasForeignKey(x => x.CourseId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- Submission (Teslimler) ----------
        modelBuilder.Entity<Submission>(e =>
        {
            e.ToTable("Teslimler");
            e.Property(x => x.AssignmentId).HasColumnName("OdevId");
            e.Property(x => x.StudentId).HasColumnName("OgrenciId");
            e.Property(x => x.FilePath).HasColumnName("DosyaYolu");
            e.Property(x => x.OriginalFileName).HasColumnName("OrijinalDosyaAdi");
            e.Property(x => x.StudentNote).HasColumnName("OgrenciNotu");
            e.Property(x => x.SubmittedAt).HasColumnName("TeslimTarihi");
            e.Property(x => x.IsLate).HasColumnName("GecTeslimMi");
            e.Property(x => x.Score).HasColumnName("Puan");
            e.Property(x => x.Feedback).HasColumnName("GeriBildirim");
            e.Property(x => x.GradedAt).HasColumnName("NotlandirmaTarihi");
            e.Property(x => x.Status).HasColumnName("Durum").HasConversion<int>();
            // Bir öğrenci bir ödeve yalnızca bir teslim kaydına sahip olur (yeniden yükleme = güncelleme)
            e.HasIndex(x => new { x.AssignmentId, x.StudentId }).IsUnique();
            e.HasOne(x => x.Assignment)
             .WithMany(a => a.Submissions)
             .HasForeignKey(x => x.AssignmentId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Student)
             .WithMany(u => u.Submissions)
             .HasForeignKey(x => x.StudentId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Announcement (Duyurular) ----------
        modelBuilder.Entity<Announcement>(e =>
        {
            e.ToTable("Duyurular");
            e.Property(x => x.Title).HasColumnName("Baslik");
            e.Property(x => x.Content).HasColumnName("Icerik");
            e.Property(x => x.CourseId).HasColumnName("DersId");
            e.Property(x => x.AuthorId).HasColumnName("YazarId");
            e.HasOne(x => x.Course)
             .WithMany(c => c.Announcements)
             .HasForeignKey(x => x.CourseId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Author)
             .WithMany(u => u.Announcements)
             .HasForeignKey(x => x.AuthorId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Notification (Bildirimler) ----------
        modelBuilder.Entity<Notification>(e =>
        {
            e.ToTable("Bildirimler");
            e.Property(x => x.UserId).HasColumnName("KullaniciId");
            e.Property(x => x.Type).HasColumnName("Tur");
            e.Property(x => x.Message).HasColumnName("Mesaj");
            e.Property(x => x.Url).HasColumnName("Baglanti");
            e.Property(x => x.IsRead).HasColumnName("OkunduMu");
            // Menüdeki "okunmamış bildirim sayısı" sorgusu için
            e.HasIndex(x => new { x.UserId, x.IsRead });
            e.HasOne(x => x.User)
             .WithMany(u => u.Notifications)
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Ortak BaseEntity alanı: CreatedAt -> OlusturmaTarihi (bütün tablolarda)
        foreach (var tip in modelBuilder.Model.GetEntityTypes().Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType)))
            modelBuilder.Entity(tip.ClrType).Property(nameof(BaseEntity.CreatedAt)).HasColumnName("OlusturmaTarihi");
    }
}
