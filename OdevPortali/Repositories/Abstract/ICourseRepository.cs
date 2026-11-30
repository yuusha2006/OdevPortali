using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

public interface ICourseRepository : IRepository<Course>
{
    Task<List<Course>> GetAllWithTeacherAsync();
    Task<List<Course>> GetByTeacherAsync(int teacherId);
    Task<List<Course>> GetByStudentAsync(int studentId);
}
