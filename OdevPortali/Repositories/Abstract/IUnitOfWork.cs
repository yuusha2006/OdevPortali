using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

/// <summary>Repository'leri tek noktada toplar, SaveChanges'i tek transaction'da çalıştırır.</summary>
public interface IUnitOfWork
{
    IUserRepository Users { get; }
    ICourseRepository Courses { get; }
    IAssignmentRepository Assignments { get; }
    ISubmissionRepository Submissions { get; }
    IRepository<Enrollment> Enrollments { get; }
    IRepository<Announcement> Announcements { get; }
    IRepository<Notification> Notifications { get; }

    Task<int> SaveAsync();
}
