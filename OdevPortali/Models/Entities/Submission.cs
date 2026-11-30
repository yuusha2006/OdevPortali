using System.ComponentModel.DataAnnotations;

namespace OdevPortali.Models.Entities;

/// <summary>Öğrencinin bir ödeve yaptığı teslim. Veritabanında "Teslimler" tablosu.</summary>
public class Submission : BaseEntity
{
    public int AssignmentId { get; set; }
    public Assignment Assignment { get; set; } = null!;

    public int StudentId { get; set; }
    public AppUser Student { get; set; } = null!;

    [Required, StringLength(300)]
    public string FilePath { get; set; } = null!;

    [StringLength(260)]
    public string OriginalFileName { get; set; } = null!;

    [StringLength(1000)]
    public string? StudentNote { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.Now;
    public bool IsLate { get; set; }

    public int? Score { get; set; }

    [StringLength(2000)]
    public string? Feedback { get; set; }

    public DateTime? GradedAt { get; set; }

    public SubmissionStatus Status { get; set; } = SubmissionStatus.Pending;
}
