using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

public interface ITeslimRepository : IRepository<Teslim>
{
    Task<List<Teslim>> GetByOdevAsync(int odevId);
    Task<Teslim?> GetOgrenciTeslimiAsync(int odevId, int ogrenciId);
    Task<List<Teslim>> GetSonTeslimlerAsync(int adet, int? ogretmenId = null);
}
