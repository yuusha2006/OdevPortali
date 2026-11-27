using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

public interface IDersRepository : IRepository<Ders>
{
    Task<List<Ders>> GetAllWithOgretmenAsync();
    Task<List<Ders>> GetByOgretmenAsync(int ogretmenId);
    Task<List<Ders>> GetByOgrenciAsync(int ogrenciId);
}
