using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

public interface ISubmissionRepository : IRepository<Submission>
{
    Task<List<Submission>> GetByAssignmentAsync(int assignmentId);
    Task<Submission?> GetStudentSubmissionAsync(int assignmentId, int studentId);
    Task<List<Submission>> GetRecentAsync(int count, int? teacherId = null);
}
