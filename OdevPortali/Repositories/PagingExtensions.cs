using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;

namespace OdevPortali.Repositories;

public static class PagingExtensions
{
    /// <summary>
    /// Sorguyu veritabanında sayfalar: önce toplam kayıt sayılır (COUNT), sonra yalnızca istenen sayfa
    /// çekilir (SQL Server'da OFFSET ... FETCH NEXT). Sorgu önceden sıralanmış olmalıdır.
    /// </summary>
    public static async Task<PagedList<T>> ToPagedListAsync<T>(this IQueryable<T> query, int page, int pageSize)
    {
        if (pageSize < 1) pageSize = 10;
        var totalCount = await query.CountAsync();
        var lastPage = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        page = Math.Clamp(page, 1, lastPage); // aralık dışı sayfa numarasında son/ilk sayfayı göster

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedList<T>(items, page, pageSize, totalCount);
    }
}
