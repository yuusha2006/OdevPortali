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
                    .Include(c => c.Classrooms).ThenInclude(cc => cc.Classroom).ThenInclude(s => s.Students)
                    .OrderBy(c => c.Code)
                    .ToListAsync();

    public async Task<List<Course>> GetByTeacherAsync(int teacherId) =>
        await _dbSet.Where(c => c.TeacherId == teacherId)
                    .Include(c => c.Classrooms).ThenInclude(cc => cc.Classroom).ThenInclude(s => s.Students)
                    .OrderBy(c => c.Code)
                    .ToListAsync();

    /// <summary>Öğrencinin sınıfına açılmış dersler (öğrenci bu derslere kendiliğinden kayıtlıdır).</summary>
    public async Task<List<Course>> GetByStudentAsync(int studentId) =>
        await _dbSet.Where(c => c.Classrooms.Any(cc => cc.Classroom.Students.Any(s => s.Id == studentId)))
                    .Include(c => c.Teacher)
                    .OrderBy(c => c.Code)
                    .ToListAsync();
}
