using OdevPortali.Data;
using OdevPortali.Models.Entities;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Repositories.Concrete;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    private IKullaniciRepository? _kullanicilar;
    private IDersRepository? _dersler;
    private IOdevRepository? _odevler;
    private ITeslimRepository? _teslimler;
    private IRepository<DersKayit>? _dersKayitlari;
    private IRepository<Duyuru>? _duyurular;

    public UnitOfWork(AppDbContext context) => _context = context;

    public IKullaniciRepository Kullanicilar => _kullanicilar ??= new KullaniciRepository(_context);
    public IDersRepository Dersler => _dersler ??= new DersRepository(_context);
    public IOdevRepository Odevler => _odevler ??= new OdevRepository(_context);
    public ITeslimRepository Teslimler => _teslimler ??= new TeslimRepository(_context);
    public IRepository<DersKayit> DersKayitlari => _dersKayitlari ??= new Repository<DersKayit>(_context);
    public IRepository<Duyuru> Duyurular => _duyurular ??= new Repository<Duyuru>(_context);

    public async Task<int> SaveAsync() => await _context.SaveChangesAsync();
}
