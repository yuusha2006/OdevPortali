using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class SubmissionRepository : Repository<Submission>, ISubmissionRepository
{
    public SubmissionRepository(AppDbContext context) : base(context) { }

    public async Task<List<Submission>> GetByAssignmentAsync(int assignmentId) =>
        await _dbSet.Where(s => s.AssignmentId == assignmentId)
                    .Include(s => s.Student)
                    .OrderBy(s => s.SubmittedAt)
                    .ToListAsync();

    public async Task<Submission?> GetStudentSubmissionAsync(int assignmentId, int studentId) =>
        await _dbSet.FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId);

    public async Task<List<Submission>> GetRecentAsync(int count, int? teacherId = null)
    {
        var q = _dbSet.Include(s => s.Student)
                      .Include(s => s.Assignment).ThenInclude(a => a.Course)
                      .AsQueryable();
        if (teacherId.HasValue)
            q = q.Where(s => s.Assignment.Course.TeacherId == teacherId.Value);
        return await q.OrderByDescending(s => s.SubmittedAt).Take(count).ToListAsync();
    }
}
