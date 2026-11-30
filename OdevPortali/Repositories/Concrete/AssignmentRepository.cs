using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class AssignmentRepository : Repository<Assignment>, IAssignmentRepository
{
    public AssignmentRepository(AppDbContext context) : base(context) { }

    public async Task<Assignment?> GetDetailsAsync(int id) =>
        await _dbSet.Include(a => a.Course).ThenInclude(c => c.Teacher)
                    .Include(a => a.Submissions)
                    .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<List<Assignment>> GetAllWithCourseAsync(int? teacherId = null)
    {
        var q = _dbSet.Include(a => a.Course).Include(a => a.Submissions).AsQueryable();
        if (teacherId.HasValue)
            q = q.Where(a => a.Course.TeacherId == teacherId.Value);
        return await q.OrderByDescending(a => a.DueDate).ToListAsync();
    }

    public async Task<List<Assignment>> GetStudentAssignmentsAsync(int studentId) =>
        await _dbSet.Where(a => a.Course.Enrollments.Any(e => e.StudentId == studentId)
                                && a.PublishedAt <= DateTime.Now)
                    .Include(a => a.Course)
                    .Include(a => a.Submissions.Where(s => s.StudentId == studentId))
                    .OrderBy(a => a.DueDate)
                    .ToListAsync();
}
