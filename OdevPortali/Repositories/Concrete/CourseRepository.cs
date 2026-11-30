using Microsoft.EntityFrameworkCore;
using OdevPortali.Data;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class CourseRepository : Repository<Course>, ICourseRepository
{
    public CourseRepository(AppDbContext context) : base(context) { }

    public async Task<List<Course>> GetAllWithTeacherAsync() =>
        await _dbSet.Include(c => c.Teacher)
                    .Include(c => c.Enrollments)
                    .OrderBy(c => c.Code)
                    .ToListAsync();

    public async Task<List<Course>> GetByTeacherAsync(int teacherId) =>
        await _dbSet.Where(c => c.TeacherId == teacherId)
                    .Include(c => c.Enrollments)
                    .OrderBy(c => c.Code)
                    .ToListAsync();

    public async Task<List<Course>> GetByStudentAsync(int studentId) =>
        await _dbSet.Where(c => c.Enrollments.Any(e => e.StudentId == studentId))
                    .Include(c => c.Teacher)
                    .OrderBy(c => c.Code)
                    .ToListAsync();
}
