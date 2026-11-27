using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

public interface IKullaniciRepository : IRepository<Kullanici>
{
    Task<Kullanici?> GetByEmailAsync(string email);
}
