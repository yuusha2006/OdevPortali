using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

/// <summary>Ödev. Veritabanında "Odevler" tablosu.</summary>
public class Assignment : BaseEntity
{
    [Required, StringLength(200)]
    public string Title { get; set; } = null!;

    [Required]
    public string Description { get; set; } = null!;

    [StringLength(300)]
    public string? AttachmentPath { get; set; }

    public DateTime PublishedAt { get; set; } = DateTime.Now;
    public DateTime DueDate { get; set; }

    public int MaxScore { get; set; } = 100;
    public bool AllowLateSubmission { get; set; }

    /// <summary>Virgülle ayrılmış uzantılar, ör: ".pdf,.zip,.docx"</summary>
    [StringLength(200)]
    public string AllowedExtensions { get; set; } = ".pdf,.zip,.rar,.docx";

    public int MaxFileSizeMB { get; set; } = 10;

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    /// <summary>Ödevin verildiği sınıflar (dersin sınıflarından seçilir). Yalnızca bu sınıflardaki öğrenciler görür.</summary>
    public ICollection<AssignmentClassroom> Classrooms { get; set; } = new List<AssignmentClassroom>();

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();

    public bool IsOverdue => DateTime.Now > DueDate;
}
