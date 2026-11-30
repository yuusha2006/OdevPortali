using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

public interface IUserRepository : IRepository<AppUser>
{
    Task<AppUser?> GetByEmailAsync(string email);
}
