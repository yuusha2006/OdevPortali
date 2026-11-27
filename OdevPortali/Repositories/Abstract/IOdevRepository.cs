using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

public interface IOdevRepository : IRepository<Odev>
{
    Task<Odev?> GetDetayAsync(int id);
    Task<List<Odev>> GetAllWithDersAsync(int? ogretmenId = null);
    Task<List<Odev>> GetOgrenciOdevleriAsync(int ogrenciId);
}
