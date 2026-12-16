using OdevPortali.Data;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    private IUserRepository? _users;
    private ICourseRepository? _courses;
    private IAssignmentRepository? _assignments;
    private ISubmissionRepository? _submissions;
    private IRepository<Enrollment>? _enrollments;
    private IRepository<Announcement>? _announcements;
    private IRepository<Notification>? _notifications;

    public UnitOfWork(AppDbContext context) => _context = context;

    public IUserRepository Users => _users ??= new UserRepository(_context);
    public ICourseRepository Courses => _courses ??= new CourseRepository(_context);
    public IAssignmentRepository Assignments => _assignments ??= new AssignmentRepository(_context);
    public ISubmissionRepository Submissions => _submissions ??= new SubmissionRepository(_context);
    public IRepository<Enrollment> Enrollments => _enrollments ??= new Repository<Enrollment>(_context);
    public IRepository<Announcement> Announcements => _announcements ??= new Repository<Announcement>(_context);
    public IRepository<Notification> Notifications => _notifications ??= new Repository<Notification>(_context);

    public async Task<int> SaveAsync() => await _context.SaveChangesAsync();
}
