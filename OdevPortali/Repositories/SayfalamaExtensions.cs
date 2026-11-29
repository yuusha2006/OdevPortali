using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;

namespace OdevPortali.Repositories;

public static class SayfalamaExtensions
{
    /// <summary>
    /// Sorguyu veritabanında sayfalar: önce toplam kayıt sayılır (COUNT), sonra yalnızca istenen sayfa
    /// çekilir (SQL Server'da OFFSET ... FETCH NEXT). Sorgu önceden sıralanmış olmalıdır.
    /// </summary>
    public static async Task<SayfaliListe<T>> SayfalaAsync<T>(this IQueryable<T> sorgu, int sayfa, int sayfaBoyutu)
    {
        if (sayfaBoyutu < 1) sayfaBoyutu = 10;
        var toplam = await sorgu.CountAsync();
        var sonSayfa = Math.Max(1, (int)Math.Ceiling(toplam / (double)sayfaBoyutu));
        sayfa = Math.Clamp(sayfa, 1, sonSayfa); // aralık dışı sayfa numarasında son/ilk sayfayı göster

        var ogeler = await sorgu.Skip((sayfa - 1) * sayfaBoyutu).Take(sayfaBoyutu).ToListAsync();
        return new SayfaliListe<T>(ogeler, sayfa, sayfaBoyutu, toplam);
    }
}
