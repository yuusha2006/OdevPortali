using OdevPortali.Models.Entities;

namespace OdevPortali.Repositories.Abstract;

/// <summary>Repository'leri tek noktada toplar, SaveChanges'i tek transaction'da çalıştırır.</summary>
public interface IUnitOfWork
{
    IKullaniciRepository Kullanicilar { get; }
    IDersRepository Dersler { get; }
    IOdevRepository Odevler { get; }
    ITeslimRepository Teslimler { get; }
    IRepository<DersKayit> DersKayitlari { get; }
    IRepository<Duyuru> Duyurular { get; }

    Task<int> SaveAsync();
}
