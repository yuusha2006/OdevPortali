using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

public interface IAssignmentRepository : IRepository<Assignment>
{
    Task<Assignment?> GetDetailsAsync(int id);
    Task<List<Assignment>> GetAllWithCourseAsync(int? teacherId = null);
    Task<List<Assignment>> GetStudentAssignmentsAsync(int studentId);
}
